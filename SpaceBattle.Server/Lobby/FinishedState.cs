namespace Battle.Server;

public sealed class FinishedState : LobbyState
{
    public override GameAction? Resolve(GameAction action) => GameAction.State;
}
