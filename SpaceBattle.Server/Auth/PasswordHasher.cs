using Microsoft.AspNetCore.Identity;

namespace Battle.Server;

public sealed class PasswordHasher
{
    private readonly PasswordHasher<string> _hasher = new();
    internal PlayerAccount Create(string name, string password) => new(name, _hasher.HashPassword(name, password));
    internal bool Verify(PlayerAccount player, string password) =>
        _hasher.VerifyHashedPassword(player.Name, player.PasswordHash, password) != PasswordVerificationResult.Failed;
}
