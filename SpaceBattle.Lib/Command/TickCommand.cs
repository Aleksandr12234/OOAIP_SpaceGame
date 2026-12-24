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
            var result = Advance(IoC.Resolve<GameState>("game"));
            if (orders.Count > 0)
                remember(result);
            Completion.SetResult(result);
        }
        catch (Exception error)
        {
            Completion.SetException(error);
        }
    }

    private GameSnapshot Advance(GameState game)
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
            var result = game.Snapshot();
            commit(result);
            return result;
        }
        catch
        {
            game.Restore(before);
            throw;
        }
    }
}
