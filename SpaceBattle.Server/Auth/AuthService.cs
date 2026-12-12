using System.Collections.Concurrent;

namespace Battle.Server;

public enum RegistrationResult { Created, Invalid, Duplicate }

public sealed class AuthService(PasswordHasher hasher)
{
    private readonly ConcurrentDictionary<string, PlayerAccount> _players = new(StringComparer.OrdinalIgnoreCase);

    public RegistrationResult Register(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > 40 ||
            password is not { Length: >= 8 and <= 128 })
            return RegistrationResult.Invalid;
        var name = username.Trim();
        return _players.TryAdd(name, hasher.Create(name, password))
            ? RegistrationResult.Created : RegistrationResult.Duplicate;
    }

    public string? Authenticate(string? username, string? password)
    {
        var name = username?.Trim();
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(password) || password.Length > 128 ||
            !_players.TryGetValue(name, out var player) ||
            !hasher.Verify(player, password))
            return null;

        return name;
    }
}
