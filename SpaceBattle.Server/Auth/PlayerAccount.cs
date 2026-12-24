namespace Battle.Server;

internal sealed record PlayerAccount(string Name, string PasswordHash)
{
    public Guid Id { get; init; } = Guid.NewGuid();
}
