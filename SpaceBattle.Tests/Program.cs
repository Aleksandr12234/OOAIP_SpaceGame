using Battle.Core;

var root = new Scope(new Dictionary<string, object> { ["shared"] = 3, ["value"] = 1 });
var child = new Scope(new Dictionary<string, object> { ["value"] = 2 }, root);
var restored = false;
new InGameScope(root, new Probe(() =>
{
    try
    {
        new InGameScope(child, new Probe(() =>
        {
            Check(IoC.Resolve<int>("shared") == 3 && IoC.Resolve<int>("value") == 2, "Parent fallback and local override");
            throw new ApplicationException();
        })).Execute();
    }
    catch (ApplicationException)
    {
        restored = ReferenceEquals(IoC.Current, root);
    }
})).Execute();
Check(restored && IoC.Current is null, "Scope restored after exception");

var builder = new GameBuilder();
using var game = builder.Create(false);
using var turbo = builder.Create(true);
var rotation = game.Submit(1, GameAction.Rotate, 90)!;
var move = game.Submit(1, GameAction.Move)!;
var other = turbo.Submit(1, GameAction.Move)!;
await Task.WhenAll(rotation, move, other);
Check(move.Result.Sequence == 2 && move.Result.First.Heading == 90 &&
    Close(move.Result.First.X, 0) && Close(move.Result.First.Y, 1), "FIFO and generated adapter reads and writes");
Check(other.Result.Sequence == 1 && other.Result.First.Heading == 0 &&
    Close(other.Result.First.X, 2) && Close(other.Result.Second.X, 0), "Independent game state and movement override");
for (var i = 0; i < 3; i++)
    await game.Submit(1, GameAction.Fire)!;
var frozen = await game.Submit(2, GameAction.Move)!;
Check(frozen.Winner == 1 && frozen.Second.Health == 0 && frozen.Sequence == 5, "Finished game rejects changes");

var pending = turbo.Submit(2, GameAction.Move)!;
turbo.Dispose();
Check((await pending).Sequence == 2 && turbo.Submit(1, GameAction.State) is null, "Shutdown drains accepted commands");

static bool Close(double a, double b) => Math.Abs(a - b) < 1e-9;
static void Check(bool passed, string name)
{
    if (!passed)
        throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}

sealed class Probe(Action run) : ICommand
{
    public void Execute() => run();
}
