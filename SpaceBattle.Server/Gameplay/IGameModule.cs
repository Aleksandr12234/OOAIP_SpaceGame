namespace Battle.Server;

public interface IGameModule
{
    GameWorker Create(bool turbo, GameSnapshot? state = null);
}
