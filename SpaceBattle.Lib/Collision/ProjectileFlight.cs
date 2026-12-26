namespace Battle.Core;

internal static class ProjectileFlight
{
    public static void Advance(GameState game)
    {
        var flying = game.Shots.ToArray();
        game.Shots.Clear();
        foreach (var shot in flying)
        {
            if (game.Winner is not null)
                break;
            Fly(game, shot);
        }
    }

    private static void Fly(GameState game, Projectile shot)
    {
        var speed = Math.Min(shot.Remaining, shot.Heavy ? 2 : 3);
        var path = ShotPath.Aim(new Vector(shot.X, shot.Y), new Angle(shot.Heading), speed);
        var target = 2 - shot.Owner;
        var hit = path.Contact(game.Position(target), Arena.Hull);
        var rock = Arena.Rocks.Min(body => path.Contact(body.Center, body.Radius));
        if (double.IsFinite(rock) && rock <= hit)
            return;
        if (double.IsFinite(hit))
            game.Damage(target, shot.Heavy ? 2 : 1);
        else if (shot.Remaining > speed)
            game.Shots.Add(shot with { X = path.End.X, Y = path.End.Y, Remaining = shot.Remaining - speed });
    }
}
