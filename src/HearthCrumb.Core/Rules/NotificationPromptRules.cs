namespace HearthCrumb.Rules;

/// <summary>When to ask for notification permission (US-ORDER-07 S4). Implemented by 005.</summary>
public static partial class NotificationPromptRules
{
    /// <summary>Wait after a denial before asking again.</summary>
    public static readonly TimeSpan ReaskAfter = TimeSpan.FromDays(30);

    /// <summary>Only after an order, and ≥ 30 days after a denial. US-ORDER-07 S4.</summary>
    public static bool CanAsk(bool hasOrdered, DateTimeOffset? lastDeniedAt, DateTimeOffset now) => throw new NotImplementedException();
}
