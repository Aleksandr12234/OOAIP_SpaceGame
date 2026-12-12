namespace Battle.Core;

internal sealed class FireAtOpponent(GameState game, int opponent) : ICommand
{
    public void Execute()
    {
        if (--game.Health[opponent] == 0)
            game.Winner = 2 - opponent;
    }
}
