using System.Text.Json;

namespace Battle.Server;

public enum RegistrationResult { Created, Invalid, Duplicate }

public sealed class AuthService
{
    private readonly Dictionary<string, PlayerAccount> _players;
    private readonly PasswordHasher _hasher;
    private readonly string _file;
    private readonly object _gate = new();

    public AuthService(PasswordHasher hasher, ServerSettings settings)
    {
        _hasher = hasher;
        _file = Path.Combine(settings.DataDirectory, "accounts.json");
        var players = File.Exists(_file)
            ? JsonSerializer.Deserialize<PlayerAccount[]>(File.ReadAllBytes(_file))
                ?? throw new InvalidDataException("Invalid accounts file.")
            : [];
        _players = players.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
    }

    public RegistrationResult Register(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > 40 ||
            password is not { Length: >= 8 and <= 128 })
            return RegistrationResult.Invalid;

        var player = _hasher.Create(username.Trim(), password);
        lock (_gate)
        {
            if (_players.ContainsKey(player.Name))
                return RegistrationResult.Duplicate;
            GamePersistence.WriteJson(_file, _players.Values.Append(player));
            _players.Add(player.Name, player);
            return RegistrationResult.Created;
        }
    }

    public string? Authenticate(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password) || password.Length > 128)
            return null;

        PlayerAccount? player;
        lock (_gate)
            _players.TryGetValue(username.Trim(), out player);
        return player is not null && _hasher.Verify(player, password) ? player.Id.ToString("N") : null;
    }
}
