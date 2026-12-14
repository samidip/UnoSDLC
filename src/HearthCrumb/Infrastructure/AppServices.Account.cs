using HearthCrumb.Presentation.Account;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HearthCrumb.Infrastructure;

/// <summary>Account (006) app services. US-ACCT-01: the sign-up/sign-in facade <see cref="AuthService"/>.</summary>
internal static partial class AppServices
{
    static partial void AddAccount(IServiceCollection services, IConfiguration config)
    {
        // IIdentityService comes from the data layer (MockIdentityService). ApiIdentityService is not built yet (see
        // ServiceCollectionExtensions.Account.cs): in Api mode the fallback answers Failed, and a data-layer registration wins.
        services.TryAddSingleton<IIdentityService, UnavailableIdentityService>();
        services.AddSingleton<AuthService>();
        services.AddSingleton<IAuthService>(sp => sp.GetRequiredService<AuthService>());
    }
}
