using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>Account (006) mock controls (FCR-5, task T028). US-ACCT-01.</summary>
public sealed partial class MockControl
{
    public IReadOnlyList<OutboxEmail> AccountOutbox => services.GetService<MockOutbox>()?.Emails ?? [];

    public bool VerifyLatestEmail()
    {
        var outbox = services.GetRequiredService<MockOutbox>();
        if (outbox.Latest(OutboxEmailKind.Verification) is not { } email || !outbox.TryUse(email.Token, out _)) return false;
        var verified = services.GetRequiredService<MockAccountStore>().MarkEmailVerified(email.MemberId);
        Changed?.Invoke(this, EventArgs.Empty); // the Account hub re-reads the Member (banner goes away)
        return verified;
    }

    /// <summary>Restores the seeded accounts and empties the outbox, so every scenario starts from members.json.</summary>
    partial void ResetAccount()
    {
        services.GetService<MockAccountStore>()?.Reset();
        services.GetService<MockOutbox>()?.Clear();
    }
}
