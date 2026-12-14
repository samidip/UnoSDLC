using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Per-store availability from Seed/availability.json plus <see cref="IMockControl.SetAvailability"/> overrides
/// (US-MENU-01 card tags, US-MENU-02 detail). A missing row means Available. Seeded "available from" times are moved to
/// the mock clock's current date so the scenario stays valid on any day. Cached under <c>availability:{storeId}</c>.
/// </summary>
public sealed class MockAvailabilityService(MockControl control, IOfflineCache cache, IClock clock) : IAvailabilityService
{
    private const string Area = "MENU";

    public async ValueTask<IImmutableList<StoreAvailability>> GetAvailabilityAsync(string storeId, CancellationToken ct)
    {
        var key = $"availability:{storeId}";
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            var cached = await cache.GetAsync<IImmutableList<StoreAvailability>>(key, ct);
            if (cached is not null) return cached.Value;
            throw;
        }

        var rows = Build(storeId);
        await cache.SetAsync(key, rows, ct);
        return rows;
    }

    /// <summary>Emits now, on every mock change and every <see cref="AvailabilityRules.RefreshInterval"/>. MENU-FR-010.</summary>
    public async IAsyncEnumerable<IImmutableList<StoreAvailability>> ObserveAvailability(string storeId, [EnumeratorCancellation] CancellationToken ct)
    {
        var changed = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
        void OnChanged(object? s, EventArgs e) => changed.Writer.TryWrite(true);
        control.Changed += OnChanged;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                yield return await GetAvailabilityAsync(storeId, ct);
                using var tick = CancellationTokenSource.CreateLinkedTokenSource(ct);
                tick.CancelAfter(AvailabilityRules.RefreshInterval);
                try { await changed.Reader.ReadAsync(tick.Token); }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            }
        }
        finally
        {
            control.Changed -= OnChanged;
        }
    }

    private IImmutableList<StoreAvailability> Build(string storeId)
    {
        var now = clock.Now;
        var rows = SeedLoader.Load<IImmutableList<StoreAvailability>>("availability.json")
            .Where(a => a.StoreId == storeId)
            .ToDictionary(a => a.MenuItemId, a => a with
            {
                AvailableFrom = a.AvailableFrom is { } from ? OnDate(now, from.Offset, TimeOnly.FromTimeSpan(from.TimeOfDay)) : null,
                UpdatedAt = now,
            }, StringComparer.Ordinal);

        foreach (var ((store, item), (status, from)) in control.AvailabilityOverrides)
        {
            if (store != storeId) continue;
            var offset = rows.TryGetValue(item, out var existing) && existing.AvailableFrom is { } f ? f.Offset : StoreOffset(now);
            rows[item] = new StoreAvailability(item, storeId, status, from is { } t ? OnDate(now, offset, t) : null, now);
        }
        return rows.Values.OrderBy(a => a.MenuItemId, StringComparer.Ordinal).ToImmutableList();
    }

    /// <summary>The store-local time <paramref name="time"/> on the mock clock's current store-local date.</summary>
    private static DateTimeOffset OnDate(DateTimeOffset now, TimeSpan offset, TimeOnly time)
    {
        var local = now.ToOffset(offset);
        return new DateTimeOffset(DateOnly.FromDateTime(local.DateTime).ToDateTime(time), offset);
    }

    /// <summary>Seed stores are all in America/Los_Angeles.</summary>
    private static TimeSpan StoreOffset(DateTimeOffset now)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles").GetUtcOffset(now); }
        catch (TimeZoneNotFoundException) { return TimeSpan.FromHours(-8); }
    }
}
