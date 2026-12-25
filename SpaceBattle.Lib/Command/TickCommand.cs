namespace Battle.Core;

internal sealed class TickCommand(IReadOnlyList<GameOrder> orders, Action<GameSnapshot> commit,
    Action<GameSnapshot> remember) : ICommand
{
    internal TaskCompletionSource<GameSnapshot> Completion { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Execute()
    {
        try
        {
            Completion.SetResult(Advance(IoC.Resolve<GameState>("game")));
        }
        catch (Exception error)
        {
            Completion.SetException(error);
        }
    }

    internal GameSnapshot Advance(GameState game)
    {
        var before = game.Snapshot();
        try
        {
            game.Tick++;
            foreach (var order in orders)
            {
                if (game.Winner is not null)
                    break;
                game.Apply(order.Player - 1, order.Action, order.Angle);
            }
            ProjectileFlight.Advance(game);
            var result = game.Snapshot();
            commit(result);
            if (orders.Count > 0)
                remember(result);
            return result;
        }
        catch
        {
            game.Restore(before);
            throw;
        }
    }
}
