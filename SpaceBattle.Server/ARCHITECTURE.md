# Игровой сервер

Структура каталогов соответствует серверной ветке [OOAnD_5](https://github.com/mercuriooooooo/OOAnD_5/tree/gateway-auth/SpaceBattle.Server).

При запуске API вызывает `ServerRuntime.AddGameServer`. Для каждой комнаты `RoomService` создаёт игровую сессию через `IGameModule`. Команда из HTTP попадает в общую `ServerQueue`. Фоновый `GatewayWorkerHostedService` находит комнату по идентификатору и передаёт сообщение в её очередь.

`History` предоставляет снимки состояния текущего матча. `Matchmaking` и `Rating` зарезервированы под будущие лабораторные.
