using HearthCrumb.Data.Mock;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data;

/// <summary>Account (006) data registration. US-ACCT-01 (WI-ACCT-01).</summary>
public static partial class ServiceCollectionExtensions
{
    static partial void AddAccountMock(IServiceCollection services)
    {
        services.AddSingleton<MockAccountStore>();
        services.AddSingleton<MockOutbox>();
        services.AddSingleton<MockIdentityService>();
        services.AddSingleton<IIdentityService>(sp => sp.GetRequiredService<MockIdentityService>());

        // One-shot controls as scenarios, so the DevPanel can trigger them without an Account section (FCR-5, T029).
        services.AddSingleton(new MockScenario("acct-verify-email", "ACCT",
            "Complete the latest verification email (ACCT-FR-002)",
            (c, ct) => { c.VerifyLatestEmail(); return ValueTask.CompletedTask; }));
    }

    // AddAccountApi: ApiIdentityService (Kiota, T046) is not built in I3: the kiota CLI is not installed, so the client was not
    // regenerated. Api mode has no IIdentityService yet; the app-side AuthService is only registered when one exists.
}
