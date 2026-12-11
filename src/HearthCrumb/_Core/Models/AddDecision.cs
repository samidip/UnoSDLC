namespace HearthCrumb.Models;

/// <summary>Result of <c>AvailabilityRules.EvaluateAdd</c>. MENU-FR-011, MENU-FR-012.</summary>
public abstract record AddDecision
{
    private AddDecision() { }

    public sealed record Allowed : AddDecision;

    public sealed record SoldOut : AddDecision;

    public sealed record NotOffered : AddDecision;

    /// <summary>Item is Available From a later time; the customer must schedule pickup at or after <paramref name="Earliest"/>.</summary>
    public sealed record RequiresScheduledPickup(DateTimeOffset Earliest) : AddDecision;
}
