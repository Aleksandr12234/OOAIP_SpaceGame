namespace Battle.Server;

public sealed class WaitingState : LobbyState
{
    public override bool CanJoin => true;
    public override GameAction? Resolve(GameAction action) =>
        action == GameAction.State ? action : null;

    internal override LobbyState OnJoin() => new PlayingState();
}
