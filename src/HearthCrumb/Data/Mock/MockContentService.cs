using System.Collections.Immutable;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Home content from Seed/content.json (US-HOME-01, WI-HOME-04). Returns what the back-office would: placements and
/// announcements active on the mock clock, store-specific plus chain-wide. Cache-through on <see cref="IOfflineCache"/>
/// (keys <c>home.featured.&lt;storeId|chain&gt;</c>, <c>home.announcements.&lt;storeId|chain&gt;</c>); offline returns the cached
/// copy with <c>IsFromCache</c>, or fails when nothing is cached (HOME-FR-011). Dismissals are device-local (HOME-FR-008).
/// </summary>
public sealed class MockContentService(MockControl control, IOfflineCache cache, IClock clock) : IContentService
{
    private const string Area = "HOME";

    public const string DismissedKey = "home.dismissed-announcements";

    public static string FeaturedKey(string? storeId) => $"home.featured.{storeId ?? "chain"}";

    public static string AnnouncementsKey(string? storeId) => $"home.announcements.{storeId ?? "chain"}";

    private readonly SemaphoreSlim _dismissGate = new(1, 1);

    private static ContentSeed Seed => SeedLoader.Load<ContentSeed>("content.json");

    public ValueTask<CachedContent<IImmutableList<FeaturedPlacement>>> GetFeaturedPlacementsAsync(string? storeId, CancellationToken ct) =>
        CacheThroughAsync(FeaturedKey(storeId), now => Seed.FeaturedPlacements
            // HOME-FR-001, HOME-FR-003: chain-wide always, store-specific only for that store; active now.
            .Where(p => p.StoreId is null || (storeId is not null && p.StoreId == storeId))
            .Where(p => FeaturedRules.IsActive(p, now))
            .ToImmutableList(), ct);

    public ValueTask<CachedContent<IImmutableList<Announcement>>> GetAnnouncementsAsync(string? storeId, CancellationToken ct) =>
        CacheThroughAsync(AnnouncementsKey(storeId), now => Seed.Announcements
            // HOME-FR-008: window contains now, store scope includes the store, newest first.
            .Where(a => a.StartsAt <= now && now < a.EndsAt)
            .Where(a => a.StoreIds is null || (storeId is not null && a.StoreIds.Contains(storeId)))
            .OrderByDescending(a => a.StartsAt)
            .ToImmutableList(), ct);

    public async ValueTask<IImmutableSet<string>> GetDismissedAnnouncementIdsAsync(CancellationToken ct)
    {
        var cached = await cache.GetAsync<IImmutableList<string>>(DismissedKey, ct);
        return (cached?.Value ?? ImmutableList<string>.Empty).ToImmutableHashSet(StringComparer.Ordinal);
    }

    public async ValueTask DismissAnnouncementAsync(string announcementId, CancellationToken ct)
    {
        await _dismissGate.WaitAsync(ct);
        try
        {
            // HOME-FR-008: per device; ids of announcements that have ended are pruned on every write.
            var now = clock.Now;
            var live = Seed.Announcements.Where(a => now < a.EndsAt).Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
            var ids = (await GetDismissedAnnouncementIdsAsync(ct)).Add(announcementId).Where(live.Contains).Order(StringComparer.Ordinal);
            await cache.SetAsync<IImmutableList<string>>(DismissedKey, ids.ToImmutableList(), ct);
        }
        finally
        {
            _dismissGate.Release();
        }
    }

    private async ValueTask<CachedContent<IImmutableList<T>>> CacheThroughAsync<T>(string key, Func<DateTimeOffset, IImmutableList<T>> fetch, CancellationToken ct)
    {
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            // HOME-FR-011: last loaded content with its timestamp.
            var cached = await cache.GetAsync<IImmutableList<T>>(key, ct);
            if (cached is not null) return new(cached.Value, cached.LastUpdated, IsFromCache: true);
            throw;
        }

        var now = clock.Now;
        var value = fetch(now);
        await cache.SetAsync(key, value, ct);
        return new(value, now, IsFromCache: false);
    }
}
