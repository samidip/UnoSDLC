using HearthCrumb.Abstractions;
using HearthCrumb.Data;
using HearthCrumb.Infrastructure.Platform.Location;
using HearthCrumb.Presentation.Stores;
using HearthCrumb.Services;

namespace HearthCrumb.Infrastructure;

/// <summary>
/// Stores (003) app services: device location (US-STORE-01), the StorePicker session memory, and the Pickup Store
/// restore at startup (US-STORE-02, US-STORE-03).
/// </summary>
internal static partial class AppServices
{
    static partial void AddStores(IServiceCollection services, IConfiguration config)
    {
        // US-STORE-01 (T040): Geolocator in Api mode; Mock mode keeps MockLocationService (IMockControl.SetLocation)
        if (config.GetDataMode() == DataMode.Api)
        {
            services.AddSingleton<ILocationService, GeolocatorLocationService>();
        }
        services.AddSingleton<StorePickerSession>();
        services.AddSingleton<PickupStoreStartupTask>();
        services.AddSingleton<IStartupTask>(sp => sp.GetRequiredService<PickupStoreStartupTask>());
    }
}
