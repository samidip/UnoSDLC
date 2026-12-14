using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>
/// Featured placements and announcements from the back-office (<c>/content/*</c>), cache-through for offline (HOME-FR-011).
/// Owned by specs/001-home (data-model.md). US-HOME-01, WI-HOME-04.
/// </summary>
public partial interface IContentService
{
    /// <summary>
    /// Placements active now: chain-wide only when <paramref name="storeId"/> is null, else store-specific plus chain-wide.
    /// Offline: the cached copy with <c>IsFromCache</c>, or throws when nothing is cached. HOME-FR-001, HOME-FR-003, HOME-FR-011.
    /// </summary>
    ValueTask<CachedContent<IImmutableList<FeaturedPlacement>>> GetFeaturedPlacementsAsync(string? storeId, CancellationToken ct);

    /// <summary>Announcements whose window contains now and whose store scope includes <paramref name="storeId"/>. HOME-FR-008, HOME-FR-011.</summary>
    ValueTask<CachedContent<IImmutableList<Announcement>>> GetAnnouncementsAsync(string? storeId, CancellationToken ct);

    /// <summary>Announcement ids dismissed on this device. HOME-FR-008.</summary>
    ValueTask<IImmutableSet<string>> GetDismissedAnnouncementIdsAsync(CancellationToken ct);

    /// <summary>Dismisses an announcement on this device (never sent to the back-office). HOME-FR-008.</summary>
    ValueTask DismissAnnouncementAsync(string announcementId, CancellationToken ct);
}
