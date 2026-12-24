namespace Battle.Server;

public abstract class LobbyState
{
    public virtual bool CanJoin => false;
    public virtual GameAction? Resolve(GameAction action) => null;
    internal virtual LobbyState OnJoin() => this;
    internal virtual LobbyState OnVictory() => this;
}

public sealed class WaitingState : LobbyState
{
    public override bool CanJoin => true;
    public override GameAction? Resolve(GameAction action) =>
        action == GameAction.State ? action : null;

    internal override LobbyState OnJoin() => new PlayingState();
}

public sealed class PlayingState : LobbyState
{
    public override GameAction? Resolve(GameAction action) => action;
    internal override LobbyState OnVictory() => new FinishedState();
}

public sealed class FinishedState : LobbyState
{
    public override GameAction? Resolve(GameAction action) => GameAction.State;
}

public sealed class ClosedState : LobbyState { }
