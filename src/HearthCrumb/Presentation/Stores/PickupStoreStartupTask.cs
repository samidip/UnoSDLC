using HearthCrumb.Abstractions;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Stores;

/// <summary>
/// US-STORE-02 S2: restores the saved Pickup Store before Main is shown (T052), so <c>IPickupStoreService.Current</c>
/// is ready for Menu and Cart. A deactivated store is cleared and reported (edge case). Also hands the services to
/// <see cref="MainModel"/> for the header StoreChip (MainModel.Stores.cs).
/// </summary>
public sealed class PickupStoreStartupTask(IPickupStoreService pickupStore, ITelemetry telemetry, IServiceProvider services) : IStartupTask
{
    /// <summary>After session restore (200), before checkout reconciliation (300).</summary>
    public int Order => 250;

    /// <summary>The result of the last restore, for hosts that show "choose again" (StoreChip.NeedsAttention).</summary>
    public PickupStoreRestoreResult? LastResult { get; private set; }

    public async ValueTask RunAsync(CancellationToken ct)
    {
        MainModel.AttachStoreServices(services);
        LastResult = await pickupStore.RestoreAsync(ct);
        if (LastResult == PickupStoreRestoreResult.StoreDeactivated) telemetry.Track(TelemetryEvents.StoreSelectionInvalidated);
    }
}
