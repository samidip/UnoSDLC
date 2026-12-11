namespace HearthCrumb.Models;

/// <summary>
/// Regular hours for one weekday. Both times null = closed all day. <c>Closes &lt;= Opens</c> means the interval
/// spans midnight into the next day; <c>Opens == Closes</c> is invalid. STORE-FR-004, STORE-FR-008.
/// </summary>
public sealed record OpeningHours(DayOfWeek Day, TimeOnly? Opens, TimeOnly? Closes);

/// <summary>
/// Store-local hours that override <see cref="Store.WeeklyHours"/> on <see cref="Date"/> only (glossary: Special Hours).
/// <c>IsClosed</c> ⇒ times null; otherwise both required and may span midnight. STORE-FR-004, STORE-FR-008.
/// </summary>
/// <param name="Reason">1–60 chars, e.g. "Christmas Day".</param>
public sealed record SpecialHours(DateOnly Date, bool IsClosed, TimeOnly? Opens, TimeOnly? Closes, string Reason);
