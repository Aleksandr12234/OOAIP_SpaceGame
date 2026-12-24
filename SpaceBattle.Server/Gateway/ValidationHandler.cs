namespace Battle.Server;

internal sealed class ValidationHandler(ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context)
    {
        var command = context.Command;
        if (command.Action is not { } action || !Enum.IsDefined(action) || command.Angle is < -180 or > 180)
            return new(400, Error: "Expected a valid action and angle from -180 to 180.");

        context.Action = action;
        return null;
    }
}
