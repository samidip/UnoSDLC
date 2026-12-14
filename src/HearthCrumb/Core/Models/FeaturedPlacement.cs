using KeyAttribute = System.ComponentModel.DataAnnotations.KeyAttribute;

namespace HearthCrumb.Models;

/// <summary>
/// Which Menu Item is featured on Home, where and when (glossary: Featured Placement). Authored in the back-office,
/// read through <c>IContentService</c>. Key: <see cref="Id"/>. US-HOME-01, HOME-FR-001, HOME-FR-003.
/// </summary>
/// <param name="Id">Unique slug (<c>[a-z0-9-]+</c>).</param>
/// <param name="MenuItemId">References <see cref="MenuItem.Id"/> (002).</param>
/// <param name="StoreId">Null = chain-wide; otherwise references <see cref="Store.Id"/> (003).</param>
/// <param name="Priority">1..100; lower is shown first.</param>
/// <param name="StartsAt">Active when <c>StartsAt ≤ now</c>.</param>
/// <param name="EndsAt">Active when <c>now &lt; EndsAt</c>; must be after <paramref name="StartsAt"/>.</param>
public sealed partial record FeaturedPlacement(
    [property: Key] string Id,
    string MenuItemId,
    string? StoreId,
    int Priority,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
