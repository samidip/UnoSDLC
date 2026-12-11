using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Per-store availability, refreshed at least every 60 s. Owned by specs/002-menu (data-model.md, F013).</summary>
public partial interface IAvailabilityService
{
    ValueTask<IImmutableList<StoreAvailability>> GetAvailabilityAsync(string storeId, CancellationToken ct);

    /// <summary>Emits the store's availability on every refresh while observed. MENU-FR-010.</summary>
    IAsyncEnumerable<IImmutableList<StoreAvailability>> ObserveAvailability(string storeId, CancellationToken ct);
}
