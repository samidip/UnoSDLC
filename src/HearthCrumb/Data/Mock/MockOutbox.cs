namespace HearthCrumb.Data.Mock;

/// <summary>Kinds of mock email (006 task T027).</summary>
public enum OutboxEmailKind
{
    Verification,
    PasswordReset,
    EmailChangeNotice,
    ExportReady,
}

/// <summary>A mock email: who it went to, what kind, and its single-use token.</summary>
public sealed partial record OutboxEmail(string Id, OutboxEmailKind Kind, string To, string MemberId, string Token, DateTimeOffset SentAt)
{
    /// <summary>True once the link in this email was used (verification, reset).</summary>
    public bool Used { get; init; }
}

/// <summary>
/// Captures the emails the identity service would send in Api mode: verification (US-ACCT-01 S1, ACCT-FR-002) now;
/// reset, email-change and export-ready with the later account stories. Newest last. Reset by <c>MockControl.ResetAccount</c>.
/// </summary>
public sealed class MockOutbox
{
    private readonly List<OutboxEmail> _emails = [];
    private readonly Lock _gate = new();
    private int _next;

    public IReadOnlyList<OutboxEmail> Emails
    {
        get { lock (_gate) return _emails.ToList(); }
    }

    public OutboxEmail Send(OutboxEmailKind kind, string to, string memberId, DateTimeOffset now)
    {
        lock (_gate)
        {
            var id = $"mail-{++_next:0000}";
            var email = new OutboxEmail(id, kind, to, memberId, Guid.NewGuid().ToString("N"), now);
            _emails.Add(email);
            return email;
        }
    }

    /// <summary>The newest unused email of <paramref name="kind"/>, or null.</summary>
    public OutboxEmail? Latest(OutboxEmailKind kind)
    {
        lock (_gate) return _emails.LastOrDefault(e => e.Kind == kind && !e.Used);
    }

    /// <summary>Marks the email with <paramref name="token"/> used. False if unknown or already used (single use).</summary>
    public bool TryUse(string token, out OutboxEmail? email)
    {
        lock (_gate)
        {
            var i = _emails.FindIndex(e => e.Token == token);
            if (i < 0 || _emails[i].Used)
            {
                email = i < 0 ? null : _emails[i];
                return false;
            }
            email = _emails[i] = _emails[i] with { Used = true };
            return true;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _emails.Clear();
            _next = 0;
        }
    }
}
