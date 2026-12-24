namespace Battle.Server;

public sealed class PlayingState : LobbyState
{
    public override GameAction? Resolve(GameAction action) => action;
    internal override LobbyState OnVictory() => new FinishedState();
}
