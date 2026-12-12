using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Battle.Server;

internal sealed record Credentials(string Name, string Password);

internal sealed class Accounts
{
    private readonly ConcurrentDictionary<string, string> _passwordHashes = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<string> _hasher = new();

    public IResult Register(Credentials input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 40 ||
            input.Password is not { Length: >= 8 and <= 128 })
            return Results.BadRequest("Expected a name and a password of 8 to 128 characters.");
        var name = input.Name.Trim();
        return _passwordHashes.TryAdd(name, _hasher.HashPassword(name, input.Password))
            ? Results.StatusCode(201) : Results.Conflict();
    }

    public async Task<IResult> Login(Credentials input, HttpContext context)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(input.Password) || input.Password.Length > 128 ||
            !_passwordHashes.TryGetValue(name, out var hash) ||
            _hasher.VerifyHashedPassword(name, hash, input.Password) == PasswordVerificationResult.Failed)
            return Results.Unauthorized();

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignInAsync(new ClaimsPrincipal(identity));
        return Results.NoContent();
    }
}
