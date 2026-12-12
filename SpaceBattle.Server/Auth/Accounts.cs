using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;

namespace Battle.Server;

public enum RegistrationResult { Created, Invalid, Duplicate }

public sealed class Accounts
{
    private readonly ConcurrentDictionary<string, string> _passwordHashes = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<string> _hasher = new();

    public RegistrationResult Register(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > 40 ||
            password is not { Length: >= 8 and <= 128 })
            return RegistrationResult.Invalid;
        var name = username.Trim();
        return _passwordHashes.TryAdd(name, _hasher.HashPassword(name, password))
            ? RegistrationResult.Created : RegistrationResult.Duplicate;
    }

    public string? Authenticate(string? username, string? password)
    {
        var name = username?.Trim();
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(password) || password.Length > 128 ||
            !_passwordHashes.TryGetValue(name, out var hash) ||
            _hasher.VerifyHashedPassword(name, hash, password) == PasswordVerificationResult.Failed)
            return null;

        return name;
    }
}
