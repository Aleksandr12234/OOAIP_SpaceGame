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

## Лабораторная 1. Игровые правила из текста

Из корня проекта введите команду и напишите одно или несколько правил. Пустая строка завершает ввод. Генератор покажет будущий код и добавит проверенные фразы в [GameRules.txt](SpaceBattle.Lib/Strategies/GameRules.txt). При ошибке он укажет номер строки и оставит файл как был.

```powershell
dotnet run --project SpaceBattle.Lib/Command/CodeGen -- input SpaceBattle.Lib/Strategies/GameRules.txt
```

Примеры альтернативных формулировок одного запрета (достаточно одной строки)

```text
Если здоровье корабля меньше двух, запретить стрельбу.
Стрелять нельзя, когда здоровье < 2.
Если у корабля меньше двух единиц здоровья, он не может стрелять.
```

Для удаления или замены правила отредактируйте TXT в UTF-8. После изменения пересоберите проект и перезапустите игру.

```powershell
dotnet build Project.sln -m:1
Get-Content SpaceBattle.Lib/obj/Debug/net8.0/GameRules.g.cs
```

### Как читаются условия

Поддерживается ограниченный язык игровых фраз. Каждая строка задаёт допуск к приказу игрока. Например, `IF Health > 0 THEN Move` разрешает движение при положительном здоровье. Корабль начинает двигаться только по команде игрока.

- Действия — движение, поворот, стрельба (Move, Rotate, Fire). Для запрета используйте «нельзя», «запретить» или deny. «Можно» и «разрешить» задают обязательное условие.
- Поля — здоровье корабля, здоровье противника, X, Y, курс, угол поворота со знаком, величина поворота без знака, номер команды (Sequence до выполнения).
- Сравнения — больше, меньше, не меньше, не больше, равно, не равно или знаки `>`, `<`, `>=`, `<=`, `=`, `==`, `!=`. Значения задаются цифрами, поддерживаются десятичная точка и запятая, а также слова от нуля до трёх.
- «И» связывает условия сильнее, чем «или». Все правила одного действия должны пропустить приказ. При отсутствии правил действие разрешено. Комментарий начинается с `#`.
- Неподдерживаемые поля и команды отклоняются. Текст пользователя не вставляется в C# напрямую.

### Что показать в PR

1. `Command/CodeGen/RuleInput.cs` принимает строки. `GameRuleParser.cs` разбирает действие, запрет или разрешение и условия.
2. `GameRuleGenerator.cs` объединяет проверки по действиям и заполняет `Templates/game-rules.txt`.
3. `Generate.targets` перед CoreCompile создаёт `GameRules.g.cs` в obj и добавляет его в сборку библиотеки.
4. `GameCore/GameWorker.cs` вызывает `GeneratedGameRules.Allows` перед созданием команды. Отклонённый приказ возвращает прежний снимок без увеличения Sequence.
5. `SpaceBattle.Tests/Action/GameRuleChecks.cs` проверяет штатные правила из репозитория. При одном очке здоровья блокируется разворот на ±180°, но остаётся поворот на 90°. Проверки перевода фраз и отказа при ошибке запускаются отдельно через `pwsh -File SpaceBattle.Tests/Action/RuleInputChecks.ps1` после Debug-сборки.
