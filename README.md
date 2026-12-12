# Battle · сервер космического боя

Учебный проект на C# и .NET 8. Две игры могут работать одновременно, каждая
со своей очередью команд, потоком, кораблями и стратегией движения.

## Структура

- `Common` — отдельные проекты генератора и HTTP-сервера.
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

1. **Battle.Server** принимает JSON и определяет игрока по токену.
2. **GameWorker** помещает команду в FIFO. Один выделенный поток последовательно
   изменяет состояние своей игры. Очередь ограничена 128 ожидающими командами.
3. **InGameScope** сохраняет текущий скоуп, устанавливает игровой и после
   выполнения восстанавливает предыдущий в `finally`. Текущий скоуп хранится
   в `ThreadLocal<Scope?>`.
4. **Scope** ищет команду и стратегию в игровом скоупе, затем в родительском.
   Таблицы регистраций копируются при создании и дальше используются для чтения.
   Изменяемые корабли принадлежат только потоку своей игры.
5. **Battle.CodeGen** перед компиляцией читает `DataType/ShipAdapters.txt` и
   `Command/CommandFactories.txt`. В `SpaceBattle.Lib/obj/Debug/net8.0/ShipAdapters.g.cs`
   появляются адаптеры, фабрика адаптеров и таблица регистрации фабрик команд.
   `MoveShip` принимает `IMovable` и `IMovement`, а `RotateShip`
   использует только `IRotatable`. Сервер не работает со словарём корабля.

`SpaceBattle.Tests` проверяет наследование и восстановление скоупов,
порядок команд, работу сгенерированных адаптеров, независимость двух игр,
завершение боя и обработку принятых команд при остановке потока.

Запись с практики определила устройство скоупов и генерации. Репозиторий
[OOAnD_5](https://github.com/mercuriooooooo/OOAnD_5) использован как справочный
пример архитектуры. Эта версия предназначена для демонстрации через HTTP API.
