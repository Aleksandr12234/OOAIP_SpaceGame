namespace Battle.Core;

public interface ICommandReceiver
{
    Task<GameSnapshot>? Submit(int player, GameAction action, int angle = 0);
}
