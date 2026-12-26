using Microsoft.Extensions.DependencyInjection;

namespace Battle.Server;

internal static class RegisterIoCDependencyAuth
{
    internal static void AddAccounts(this IServiceCollection services)
    {
        services.AddSingleton<PasswordHasher>();
        services.AddSingleton<AuthService>();
    }
}
