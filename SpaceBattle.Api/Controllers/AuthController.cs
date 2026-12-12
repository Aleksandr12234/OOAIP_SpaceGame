using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Battle.Api;

[ApiController]
public sealed class AuthController(AuthService accounts) : ControllerBase
{
    [HttpPost("/api/accounts")]
    public IResult Register(Credentials input) =>
        accounts.Register(input.Name, input.Password) switch
        {
            RegistrationResult.Created => Results.StatusCode(201),
            RegistrationResult.Invalid => Results.BadRequest("Expected a name and a password of 8 to 128 characters."),
            _ => Results.Conflict()
        };

    [HttpPost("/api/login")]
    public async Task<IResult> Login(Credentials input)
    {
        if (accounts.Authenticate(input.Name, input.Password) is not { } name)
            return Results.Unauthorized();
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return Results.NoContent();
    }
    [HttpPost("/api/logout")]
    public async Task<IResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Results.NoContent();
    }
}
