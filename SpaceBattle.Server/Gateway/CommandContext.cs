namespace Battle.Server;

internal sealed class CommandContext(GatewayCommand command)
{
    public GatewayCommand Command => command;
    public GameMembership Room { get; set; } = null!;
    public int Player { get; set; }
    public GameAction Action { get; set; }
}
