# Battle · сервер космического боя

Учебный проект на C# и .NET 8. Несколько игр могут работать одновременно, каждая
со своей очередью команд, потоком, кораблями и стратегией движения.

## Структура

- `Common/core.dll` и `Common/scopes.dll` — учебные библиотеки IoC и скоупов. Файлы взяты из [OOAnD_5, коммит fe4417b](https://github.com/mercuriooooooo/OOAnD_5/tree/fe4417ba53ebffcf5f08ade756510ae8533565ea/Common).
- `Common/Server` — исходный HTTP-сервер.
- `SpaceBattle.Lib` — игровая библиотека. `Action` содержит игровые действия,
  `Command` — их фабрики и выполнение в скоупе, `DataType` — модель корабля
  и схему адаптеров, `GameCore` — инициализацию и очередь игры,
  `Interfaces` — контракты, `Strategies` — стратегию движения и IoC.
- `SpaceBattle.Tests` — проверки по тем же ролям.
- `Collision` в обоих проектах описывает место будущей реализации столкновений.

## Запуск из терминала VS Code

```powershell
dotnet build Project.sln -m:1
dotnet run --no-build --project SpaceBattle.Tests
dotnet run --no-build --project Common/Server --urls http://127.0.0.1:5080
```

После запуска сервера выполните во втором терминале:

```powershell
$url = 'http://127.0.0.1:5080'
$owner = Invoke-RestMethod "$url/games" -Method Post -ContentType application/json -Body '{"turbo":false}'
$guest = Invoke-RestMethod "$url/games/$($owner.gameId)/join" -Method Post
$route = "$url/games/$($owner.gameId)/commands"
$turn = @{token=$owner.token; action='Rotate'; angle=90} | ConvertTo-Json
Invoke-RestMethod $route -Method Post -ContentType application/json -Body $turn
$move = @{token=$owner.token; action='Move'} | ConvertTo-Json
Invoke-RestMethod $route -Method Post -ContentType application/json -Body $move
```

Ожидаемый результат после второй команды — `sequence = 2`, курс первого
корабля 90°, координаты X ≈ 0, Y = 1. Новая игра с `turbo = true` наследует
те же команды и проходит две единицы за одно движение. `State` читает
состояние через ту же очередь. `Fire` демонстрирует завершение боя после
трёх попаданий: в этой версии он напрямую уменьшает прочность противника.
Владелец закрывает игру запросом `DELETE /games/{id}` с заголовком
`Authorization: Bearer <token владельца>`.

## Как проходит команда

1. **Battle.Server** принимает JSON, определяет игрока по токену и передаёт команду в общую входную FIFO-очередь.
   **CommandDispatcher** читает её и по ID игры отправляет команду нужному GameWorker.
   Диспетчер сразу переходит к следующей команде, а HTTP-запрос ждёт результат своей игры.
2. **GameWorker** помещает команду в локальную FIFO. Один выделенный поток последовательно
   изменяет состояние своей игры. Очередь ограничена 128 ожидающими командами.
3. **InGameScope** устанавливает скоуп матча через `IoC.Scope.Current.Set` и возвращает прежний в `finally`.
4. **Scope** создаёт дочернюю область через учебную DLL и регистрирует зависимости через `IoC.Register`. Фабрики и обычный шаг лежат в общем скоупе, состояние и переопределение скорости — в игровом.

## Как показать кодогенерацию

Откройте файлы в следующем порядке.

1. `SpaceBattle.Lib/DataType/Adapters/ShipAdapters.txt` перечисляет имена интерфейсов. Откройте рядом `IMovable.cs` и `IRotatable.cs`. Генератор компилирует эти исходники по ссылке из своего проекта.
2. `AdapterSchemaReader.cs` находит тип по имени. `AdapterBuilder.cs` вызывает `GetProperties()` и определяет доступные get/set. `Templates/property.txt` задаёт форму свойства. `AdapterGenerator.cs` собирает классы и фабрику. Геттер получает значение через `App.Ioc.Resolve` по ключу `Ship.Get`, сеттер запрашивает команду `Ship.Set` и вызывает `Execute()`. Регистрации находятся в `AdapterBindings.cs`.
3. `SpaceBattle.Lib/DataType/Adapters/SpaceBattle.Adapters.csproj` задаёт входную схему.
   `SpaceBattle.Lib/Command/CodeGen/Generate.targets` запускает генератор перед компиляцией.
   После Debug-сборки исходник находится в
   `SpaceBattle.Lib/DataType/Adapters/obj/Debug/net8.0/ShipAdapters.g.cs`, а собранная библиотека —
   в `SpaceBattle.Lib/DataType/Adapters/bin/Debug/net8.0/SpaceBattle.Adapters.dll`.
4. Другая схема, `SpaceBattle.Lib/Command/CommandFactories.txt`, связывает
   действия с фабриками команд. По ней `CommandRegistryGenerator.cs` формирует реестр, а `GeneratedFileWriter.cs` записывает
   `SpaceBattle.Lib/obj/Debug/net8.0/CommandFactories.g.cs`. Таблица компилируется
   вместе с игровыми командами. В этот же файл попадают стратегии из
   `Strategies/MovementRules.txt`: Standard задаёт шаг в одну единицу, Turbo —
   в две. `GameBuilder` регистрирует Standard в общем скоупе и подставляет
   Turbo при создании игры в турборежиме.
5. В `SpaceBattle.Tests/DataType/ValueChecks.cs` проверяются имя DLL, запись
   через сгенерированный адаптер и чтение из того же объекта. Через HTTP
   результат виден в поле `first` у снимка после команды движения.

Запись с практики определила устройство скоупов и генерации. Репозиторий
[OOAnD_5](https://github.com/mercuriooooooo/OOAnD_5) использован как справочный
пример архитектуры. Эта версия предназначена для демонстрации через HTTP API.
