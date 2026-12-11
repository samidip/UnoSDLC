using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using HearthCrumb.Models;

namespace HearthCrumb.Rules
{
    /// <summary>Promo Code eligibility and discount (R3). CART-FR-014.</summary>
    public static partial class PromoRules
    {
        public static PromoValidationResult Evaluate(PromoCode promo, Cart cart, PriceSummary summary, DateTimeOffset now) => throw new NotImplementedException();
    }

    /// <summary>Reorder choices. ORDER-FR-015, US-ORDER-05 S3/S4.</summary>
    public static partial class ReorderRules
    {
        public static bool NeedsStoreChoice(string orderStoreId, string? pickupStoreId) => throw new NotImplementedException();

        public static bool NeedsMergeChoice(Cart? cart) => throw new NotImplementedException();
    }

    /// <summary>Store hours in the store's own time zone. STORE-FR-004, STORE-FR-008, SC-STORE-003, SC-STORE-004.</summary>
    public static partial class StoreHoursRules
    {
        public static readonly TimeSpan ClosingSoonWindow = TimeSpan.FromMinutes(30);

        public const int NextOpeningSearchDays = 14;

        private static readonly ConcurrentDictionary<string, TimeZoneInfo> Zones = new(StringComparer.Ordinal);

        public static (TimeOnly Opens, TimeOnly Closes)? GetEffectiveInterval(Store store, DateOnly localDate)
        {
            var special = FindSpecial(store, localDate);
            if (special is not null)
            {
                return special.IsClosed || special.Opens is null || special.Closes is null
                    ? null
                    : (special.Opens.Value, special.Closes.Value);
            }

            var weekly = store.WeeklyHours.FirstOrDefault(h => h.Day == localDate.DayOfWeek);
            return weekly is { Opens: { } opens, Closes: { } closes } ? (opens, closes) : null;
        }

        public static StoreStatus GetStatus(Store store, DateTimeOffset nowUtc)
        {
            var local = ToStoreLocal(store, nowUtc);
            var today = DateOnly.FromDateTime(local);

            foreach (var date in new[] { today.AddDays(-1), today })
            {
                if (Interval(store, date) is not { } open || local < open.Start || local >= open.End) continue;

                var special = FindSpecial(store, date);
                var state = open.End - local <= ClosingSoonWindow ? StoreOpenState.ClosingSoon : StoreOpenState.Open;
                return new StoreStatus(state, open.End, null, special is not null, special?.Reason);
            }

            DateTime? next = null;
            for (var i = 0; i <= NextOpeningSearchDays && next is null; i++)
            {
                if (Interval(store, today.AddDays(i)) is { } candidate && candidate.Start > local) next = candidate.Start;
            }

            var todaySpecial = FindSpecial(store, today);
            return new StoreStatus(StoreOpenState.Closed, null, next, todaySpecial is not null, todaySpecial?.Reason);
        }

        public static bool IsOpenAt(Store store, DateTimeOffset instantUtc) =>
            GetStatus(store, instantUtc).State != StoreOpenState.Closed;

        public static IImmutableList<StoreDayHours> GetWeek(Store store, DateTimeOffset nowUtc)
        {
            var today = DateOnly.FromDateTime(ToStoreLocal(store, nowUtc));
            return Enumerable.Range(0, 7)
                .Select(i =>
                {
                    var date = today.AddDays(i);
                    var interval = GetEffectiveInterval(store, date);
                    return new StoreDayHours(date, date.DayOfWeek, interval?.Opens, interval?.Closes, i == 0, FindSpecial(store, date));
                })
                .ToImmutableList();
        }

        public static IImmutableList<SpecialHours> GetUpcomingSpecialHours(Store store, DateTimeOffset nowUtc, int days = 14)
        {
            var today = DateOnly.FromDateTime(ToStoreLocal(store, nowUtc));
            var end = today.AddDays(days);
            return store.SpecialHours.Where(s => s.Date >= today && s.Date < end).OrderBy(s => s.Date).ToImmutableList();
        }

        public static DateTime ToStoreLocal(Store store, DateTimeOffset instant) =>
            TimeZoneInfo.ConvertTime(instant, Zone(store.TimeZoneId)).DateTime;

        private static TimeZoneInfo Zone(string id) => Zones.GetOrAdd(id, TimeZoneInfo.FindSystemTimeZoneById);

        private static SpecialHours? FindSpecial(Store store, DateOnly date) =>
            store.SpecialHours.FirstOrDefault(s => s.Date == date);

        private static (DateTime Start, DateTime End)? Interval(Store store, DateOnly date)
        {
            if (GetEffectiveInterval(store, date) is not { } hours) return null;
            var start = date.ToDateTime(hours.Opens);
            var end = hours.Closes <= hours.Opens ? date.AddDays(1).ToDateTime(hours.Closes) : date.ToDateTime(hours.Closes);
            return (start, end);
        }

        internal static bool TryGetZone(string? timeZoneId, out TimeZoneInfo zone)
        {
            if (!string.IsNullOrWhiteSpace(timeZoneId))
            {
                if (Zones.TryGetValue(timeZoneId, out var cached))
                {
                    zone = cached;
                    return true;
                }
                if (TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var found))
                {
                    zone = Zones.GetOrAdd(timeZoneId, found);
                    return true;
                }
            }
            zone = TimeZoneInfo.Utc;
            return false;
        }
    }

    /// <summary>Which maps handoff to build (003 research R7).</summary>
    public enum LinkTarget
    {
        Android,
        Ios,
        Web,
    }

    /// <summary>Directions and dialer URIs (003 research R7). STORE-FR-009.</summary>
    public static partial class StoreLinkRules
    {
        public static Uri DirectionsUri(Store store, LinkTarget target) => throw new NotImplementedException();

        public static Uri CallUri(Store store) => throw new NotImplementedException();
    }

    /// <summary>Store distance, sorting and search merging. STORE-FR-001, STORE-FR-003, STORE-FR-011.</summary>
    public static partial class StoreSearchRules
    {
        public const double EarthRadiusMiles = 3958.8;

        public const double NearbyLimitMiles = 50;

        public static double DistanceMiles(GeoPoint a, GeoPoint b)
        {
            static double Rad(double deg) => deg * Math.PI / 180d;
            var dLat = Rad(b.Latitude - a.Latitude);
            var dLon = Rad(b.Longitude - a.Longitude);
            var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                  + Math.Cos(Rad(a.Latitude)) * Math.Cos(Rad(b.Latitude)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return 2 * EarthRadiusMiles * Math.Asin(Math.Min(1d, Math.Sqrt(h)));
        }

        public static StoreSearchResult SortByDistance(IEnumerable<Store> stores, GeoPoint origin)
        {
            var withDistance = Active(stores).Select(s => new StoreWithDistance(s, DistanceMiles(origin, s.Location))).ToList();
            if (withDistance.Count == 0 || withDistance.Min(s => s.DistanceMiles!.Value) > NearbyLimitMiles)
            {
                return new StoreSearchResult(null, origin, null, StoreSearchOutcome.NoneNearby, ByName(withDistance).ToImmutableList());
            }

            var sorted = withDistance.OrderBy(s => s.DistanceMiles).ThenBy(s => s.Store.Name, StringComparer.CurrentCultureIgnoreCase);
            return new StoreSearchResult(null, origin, null, StoreSearchOutcome.Nearby, sorted.ToImmutableList());
        }

        public static StoreSearchResult Merge(IEnumerable<Store> stores, string query, GeoPoint? origin, IReadOnlyCollection<string> nameMatchIds)
        {
            var list = stores as IReadOnlyCollection<Store> ?? stores.ToList();
            var trimmed = query.Trim();
            if (origin is not null)
            {
                var byDistance = SortByDistance(list, origin);
                var outcome = byDistance.Outcome == StoreSearchOutcome.Nearby ? StoreSearchOutcome.PlaceMatches : byDistance.Outcome;
                return byDistance with { Query = trimmed, Outcome = outcome };
            }

            var ids = nameMatchIds.ToHashSet(StringComparer.Ordinal);
            var named = Active(list).Where(s => ids.Contains(s.Id)).ToList();
            if (named.Count > 0)
            {
                var ranked = named
                    .OrderBy(s => s.Name.StartsWith(trimmed, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
                    .ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(s => new StoreWithDistance(s, null));
                return new StoreSearchResult(trimmed, null, null, StoreSearchOutcome.NameMatches, ranked.ToImmutableList());
            }

            return All(list) with { Query = trimmed, Outcome = StoreSearchOutcome.NoMatches };
        }

        public static StoreSearchResult MatchLocally(IEnumerable<Store> stores, string query)
        {
            var list = stores as IReadOnlyCollection<Store> ?? stores.ToList();
            var trimmed = query.Trim();
            var ids = Active(list)
                .Where(s => Contains(s.Name, trimmed) || Contains(s.Address.City, trimmed) || Contains(s.Address.PostalCode, trimmed))
                .Select(s => s.Id)
                .ToList();
            return Merge(list, trimmed, null, ids);
        }

        public static StoreSearchResult All(IEnumerable<Store> stores) =>
            new(null, null, null, StoreSearchOutcome.All,
                ByName(Active(stores).Select(s => new StoreWithDistance(s, null))).ToImmutableList());

        public static (double Miles, int Decimals) DisplayDistance(double miles)
        {
            var tenths = Math.Round(Math.Max(0d, miles), 1, MidpointRounding.AwayFromZero);
            return tenths < 10d ? (tenths, 1) : (Math.Round(miles, 0, MidpointRounding.AwayFromZero), 0);
        }

        public static bool IsZip(string query) => query.Trim() is { Length: 5 } q && q.All(char.IsAsciiDigit);

        private static IEnumerable<Store> Active(IEnumerable<Store> stores) => stores.Where(s => s.IsActive);

        private static IEnumerable<StoreWithDistance> ByName(IEnumerable<StoreWithDistance> stores) =>
            stores.OrderBy(s => s.Store.Name, StringComparer.CurrentCultureIgnoreCase);

        private static bool Contains(string value, string query) =>
            query.Length > 0 && value.Contains(query, StringComparison.CurrentCultureIgnoreCase);
    }

    /// <summary>Whether a store can become the Pickup Store. STORE-FR-006, STORE-FR-007.</summary>
    public static partial class StoreSelectionRules
    {
        public static StoreSelectionCheck Check(Store store, string? currentStoreId, int cartLineCount)
        {
            if (!store.IsActive) return StoreSelectionCheck.Inactive;
            if (!store.IsAcceptingOrders) return StoreSelectionCheck.NotAcceptingOrders;
            if (string.Equals(currentStoreId, store.Id, StringComparison.Ordinal)) return StoreSelectionCheck.AlreadySelected;

            return currentStoreId is not null && cartLineCount > 0
                ? StoreSelectionCheck.RequiresSwitchWarning
                : StoreSelectionCheck.Allowed;
        }

        public static bool IsBlocked(StoreSelectionCheck check) =>
            check is StoreSelectionCheck.Inactive or StoreSelectionCheck.NotAcceptingOrders;
    }

    /// <summary>Order times on the store's clock, never the device's (PCR-01 / DCR-01).</summary>
    public static class StoreTime
    {
        public static DateTimeOffset ToStoreLocal(DateTimeOffset at, string? timeZoneId) =>
            ToStoreLocal(at, timeZoneId, out _);

        public static DateTimeOffset ToStoreLocal(DateTimeOffset at, string? timeZoneId, out bool usedFallback)
        {
            usedFallback = !StoreHoursRules.TryGetZone(timeZoneId, out var zone);
            if (usedFallback)
            {
                Trace.TraceWarning("StoreTime: unknown store time zone '{0}', showing UTC", timeZoneId ?? "(null)");
            }
            return TimeZoneInfo.ConvertTime(at, zone);
        }

        public static int DaysFrom(DateTimeOffset now, DateTimeOffset at, string? timeZoneId)
        {
            var today = DateOnly.FromDateTime(ToStoreLocal(now, timeZoneId).DateTime);
            var day = DateOnly.FromDateTime(ToStoreLocal(at, timeZoneId).DateTime);
            return day.DayNumber - today.DayNumber;
        }
    }
}
