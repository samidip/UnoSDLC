using KeyAttribute = System.ComponentModel.DataAnnotations.KeyAttribute;

namespace HearthCrumb.Models;

/// <summary>A menu grouping (glossary: Category). Key: <see cref="Id"/>. MENU-FR-001.</summary>
/// <param name="Id">One of breads, pastries, cakes-tarts, cookies-bars, savory, drinks, seasonal.</param>
/// <param name="SortOrder">≥ 0, unique; bakery-defined order. MENU-FR-001.</param>
/// <param name="ActiveFrom">With <paramref name="ActiveUntil"/>: both null = always active (used by Seasonal).</param>
public sealed partial record Category(
    [property: Key] string Id,
    string Name,
    int SortOrder,
    string? ImageUrl = null,
    DateOnly? ActiveFrom = null,
    DateOnly? ActiveUntil = null);
