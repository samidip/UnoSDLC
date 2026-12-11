namespace HearthCrumb.Models;

/// <summary>Open state of a store at an instant.</summary>
public enum StoreOpenState
{
    Open,
    ClosingSoon,
    Closed,
}

/// <summary>Derived (not persisted). Produced by <c>StoreHoursRules.GetStatus</c>. STORE-FR-004, SC-STORE-004.</summary>
/// <param name="NextOpenLocal">When closed: earliest opening within 14 days; null = "Closed until further notice".</param>
public sealed record StoreStatus(
    StoreOpenState State,
    DateTime? ClosesAtLocal,
    DateTime? NextOpenLocal,
    bool IsSpecialHours,
    string? SpecialHoursReason);

/// <summary>Derived (not persisted). One row of <c>StoreHoursRules.GetWeek</c>. STORE-FR-008.</summary>
public sealed record StoreDayHours(
    DateOnly Date,
    DayOfWeek Day,
    TimeOnly? Opens,
    TimeOnly? Closes,
    bool IsToday,
    SpecialHours? Special);
