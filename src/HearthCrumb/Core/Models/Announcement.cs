using System.Collections.Immutable;
using KeyAttribute = System.ComponentModel.DataAnnotations.KeyAttribute;

namespace HearthCrumb.Models;

/// <summary>
/// A bakery announcement shown on Home (glossary: Announcement), e.g. holiday hours or a seasonal launch. Key: <see cref="Id"/>.
/// Displayed by WI-HOME-04 (R3); defined now because <c>IContentService</c> (US-HOME-01 seam) returns it. HOME-FR-008.
/// </summary>
/// <param name="Title">1–60 chars.</param>
/// <param name="Body">1–200 chars (the "short text").</param>
/// <param name="ImageUrl">Optional, absolute https.</param>
/// <param name="Link">Optional link target (WI-HOME-04 S2). An invalid link is treated as no link.</param>
/// <param name="StoreIds">Null = all stores; otherwise only for these Pickup Stores.</param>
/// <param name="EndsAt">After <paramref name="StartsAt"/>; not shown from then on (WI-HOME-04 S4).</param>
/// <param name="IsDismissible">Dismissal is per device (HOME-FR-008).</param>
public sealed partial record Announcement(
    [property: Key] string Id,
    string Title,
    string Body,
    Uri? ImageUrl,
    AnnouncementLink? Link,
    IImmutableList<string>? StoreIds,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    bool IsDismissible = true);

/// <summary>Where an <see cref="Announcement"/> leads. <see cref="Target"/> is an id, or an absolute https URL for <see cref="AnnouncementLinkType.Url"/>.</summary>
public sealed record AnnouncementLink(AnnouncementLinkType Type, string Target);

/// <summary>Kind of <see cref="AnnouncementLink"/> target: ItemDetail, Menu category, StoreDetail, or the external browser.</summary>
public enum AnnouncementLinkType
{
    MenuItem,
    Category,
    Store,
    Url,
}
