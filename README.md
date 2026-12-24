# Battle · сервер космического боя

Учебный проект на C# и .NET 8. Несколько игр могут работать одновременно, каждая
со своей очередью команд, потоком, кораблями и стратегией движения.

## Структура

- `Common/core.dll` и `Common/scopes.dll` — учебные библиотеки IoC и скоупов. Файлы взяты из [OOAnD_5, коммит fe4417b](https://github.com/mercuriooooooo/OOAnD_5/tree/fe4417ba53ebffcf5f08ade756510ae8533565ea/Common).
- `SpaceBattle.Api` принимает HTTP-запросы. `SpaceBattle.Server` управляет аккаунтами, комнатами и очередью. Генератор и адаптеры находятся внутри `SpaceBattle.Lib`. Игровые скоупы реализованы в `Strategies`.
- `SpaceBattle.Lib` — игровая библиотека. `Action` содержит игровые действия,
  `Command` — их фабрики и выполнение в скоупе, `DataType` — вектор, угол и снимки состояния, `GameCore` — инициализацию и очередь игры,
  `Interfaces` — контракты, `Strategies` — стратегию движения и IoC.
- `SpaceBattle.Tests` — проверки по тем же ролям.
- `Collision/ShotPath.cs` строит отрезок выстрела и проверяет пересечение с круглым корпусом.

## Запуск из терминала VS Code

```powershell
dotnet build Project.sln -m:1
dotnet run --no-build --project SpaceBattle.Tests
dotnet run --no-build --project SpaceBattle.Api --urls http://127.0.0.1:5080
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
состояние через ту же очередь. Корабли начинают в точках (0, 0) и (8, 0),
развёрнутые друг к другу. Команда `Fire` проверяет отрезок длиной 12 единиц
вдоль текущего курса. Касание корпуса радиусом 0,5 засчитывается как попадание.
Третье попадание завершает матч. После поворота на 90° из примера выстрел пройдёт мимо.
Владелец закрывает игру запросом `DELETE /games/{id}` с заголовком
`Authorization: Bearer <token владельца>`.

## Как проходит команда

1. **SpaceBattle.Api** принимает JSON, определяет игрока по токену и передаёт команду в общую входную FIFO-очередь.
   **GatewayWorkerHostedService** читает её и по ID игры отправляет команду нужному GameWorker.
   Диспетчер сразу переходит к следующей команде, а HTTP-запрос ждёт результат своей игры.
2. **GameWorker** помещает команду в локальную FIFO. Один выделенный поток последовательно
   изменяет состояние своей игры. Очередь ограничена 128 ожидающими командами.
3. **InGameScope** сохраняет текущий скоуп, устанавливает игровой и после
   выполнения восстанавливает предыдущий в `finally`. Текущий скоуп хранится
   в `ThreadLocal<Scope?>`.
4. **Scope** ищет команду и стратегию в игровом скоупе, затем в родительском.
   Таблицы регистраций копируются при создании и дальше используются для чтения.
   Изменяемые корабли принадлежат только потоку своей игры.
5. При попадании макрокоманда выполняет два действия по порядку. Первое снимает
   единицу прочности, второе проверяет победу. Если один шаг макрокоманды
   выбрасывает исключение, последующие шаги пропускаются. Пустая макрокоманда
   ничего не изменяет.

## Как показать кодогенерацию

Откройте файлы в следующем порядке.

1. В `SpaceBattle.Lib/DataType/Adapters/ShipAdapters.txt` найдите свойство `double X` контракта
   `IMovable`. Реальный интерфейс и класс хранения `ShipObject` лежат рядом.
2. Откройте `SpaceBattle.Lib/Templates/property.txt`. Генератор подставляет
   `double` вместо `{{Type}}` и `X` вместо `{{Name}}`. Сеттер вызывает
   `ship.Write(nameof(X), value)`. В `Command/CodeGen/AdapterSchemaReader.cs` схема разбирается на контракты и свойства.
   В `Command/CodeGen/AdapterGenerator.cs` видна
   сборка свойств в класс адаптера и методов в фабрику `ShipAdapterFactory`.
   Шаблоны входят в DLL генератора как ресурсы.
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

## Очереди лобби

Для N открытых лобби есть N + 1 очередь: одна общая входная и по одной
локальной на лобби. Например, три лобби дают четыре очереди.
Входная и каждая локальная очередь вмещают до 128 ожидающих команд.
Если очередь заполнена, HTTP API отвечает 429. Сервер поддерживает до 32 открытых лобби.
## HTTP-шлюз

Сервер выдаёт токен места при создании комнаты или входе второго игрока.
Для общего маршрута отправьте этот токен в заголовке Authorization.
В теле указываются ID игры, действие и угол поворота.

```powershell
$headers = @{Authorization = "Bearer $($owner.token)"}
$message = @{gameId=$owner.gameId; action='Move'} | ConvertTo-Json
Invoke-RestMethod "$url/api/gateway" -Method Post -Headers $headers -ContentType application/json -Body $message
```

Шлюз определяет игрока по токену в указанной комнате. До входа соперника
разрешено читать состояние. Оба маршрута команд используют одну проверку
участника, лимит 40 запросов за секундное окно на место и общий диспетчер.
При исчерпании лимита или заполнении очереди сервер отвечает HTTP 429.
Результат успешного запроса содержит снимок после выполнения команды.

### Аккаунты

`POST /api/accounts` регистрирует имя и пароль (от 8 до 128 символов),
`POST /api/login` с теми же полями выдаёт cookie, `POST /api/logout`
завершает сессию клиента. Если создать комнату или войти в неё с этой cookie,
сервер запоминает аккаунт участника. В последующих запросах к шлюзу можно
использовать cookie. Клиент с Bearer-токеном места также может управлять
соответствующим кораблём. Комнаты, аккаунты и ключи сессий хранятся в памяти
процесса. Для сетевого развёртывания с паролями требуется HTTPS.

Проверка запущенного сервера в PowerShell 7:

```powershell
./SpaceBattle.Tests/GameCore/GatewayChecks.ps1 -BaseUrl http://127.0.0.1:5080
```
