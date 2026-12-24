namespace Battle.Server;

public abstract class LobbyState
{
    public virtual bool CanJoin => false;
    public virtual GameAction? Resolve(GameAction action) => null;
    internal virtual LobbyState OnJoin() => this;
    internal virtual LobbyState OnVictory() => this;
}
