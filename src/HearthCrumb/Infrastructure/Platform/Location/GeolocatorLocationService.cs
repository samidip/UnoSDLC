// Geolocator is implemented on Android, iOS and WebAssembly only (Uno0001 elsewhere): compile its calls there.
#if __ANDROID__ || ANDROID || __IOS__ || IOS || __WASM__
#define HAS_GEOLOCATOR
#endif
using HearthCrumb.Services;
#if HAS_GEOLOCATOR
using Windows.Devices.Geolocation;
#endif

namespace HearthCrumb.Infrastructure.Platform.Location;

/// <summary>
/// Device location for US-STORE-01 (find stores near me) in Api data mode, over Uno's <see cref="Geolocator"/>
/// (research R1). Geolocator is implemented on Android, iOS and WebAssembly; on Skia Desktop (Windows, macOS, Linux)
/// this reports <see cref="LocationPermission.Unsupported"/> and StorePicker opens in manual search (STORE-FR-003).
/// <list type="bullet">
/// <item><see cref="CheckPermissionAsync"/> never shows the OS prompt (STORE-FR-002, NFR-SEC-05).</item>
/// <item><see cref="RequestPermissionAsync"/> is the only call that can prompt, and is a no-op once denied this session.</item>
/// <item><see cref="GetCurrentPositionAsync"/> times out after 10 s and returns null.</item>
/// </list>
/// Coordinates stay on the device: they are never logged or sent (NFR-SEC-05).
/// </summary>
public sealed class GeolocatorLocationService(IServiceProvider services) : ILocationService
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Lock _gate = new();
    private bool _deniedThisSession;
    private bool _grantedThisSession;
    private GeoPoint? _lastKnown;
#if HAS_GEOLOCATOR
    private Geolocator? _geolocator;

    /// <summary>Geolocator exists on Android, iOS and the browser; not on Skia Desktop (research R1).</summary>
    public static bool IsSupported => true;
#else
    public static bool IsSupported => false;
#endif

    public bool DeniedThisSession
    {
        get { lock (_gate) return _deniedThisSession; }
    }

    public GeoPoint? LastKnownPosition
    {
        get { lock (_gate) return _lastKnown; }
    }

    public ValueTask<LocationPermission> CheckPermissionAsync(CancellationToken ct)
    {
        // STORE-FR-002: read-only checks, never a prompt
        if (!IsSupported) return ValueTask.FromResult(LocationPermission.Unsupported);
        lock (_gate)
        {
            if (_deniedThisSession) return ValueTask.FromResult(LocationPermission.Denied);
            if (_grantedThisSession) return ValueTask.FromResult(LocationPermission.Granted);
        }
        return ValueTask.FromResult(PlatformPermission());
    }

    public async ValueTask<LocationPermission> RequestPermissionAsync(CancellationToken ct)
    {
        // STORE-FR-002: called only after the in-app explanation (StorePicker.LocationPrompt)
        var current = await CheckPermissionAsync(ct);
        if (current is LocationPermission.Unsupported or LocationPermission.ServicesOff or LocationPermission.Granted) return current;
        if (current == LocationPermission.Denied)
        {
            lock (_gate) _deniedThisSession = true;
            return current;
        }

        bool allowed;
        try
        {
            allowed = await RequestAccessAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            allowed = false;
        }

        if (allowed)
        {
            lock (_gate) _grantedThisSession = true;
            return LocationPermission.Granted;
        }

        // Android answers Denied when location services are off: report that case separately (edge case)
        if (PlatformPermission() == LocationPermission.ServicesOff) return LocationPermission.ServicesOff;
        lock (_gate) _deniedThisSession = true;
        return LocationPermission.Denied;
    }

    public async ValueTask<GeoPoint?> GetCurrentPositionAsync(CancellationToken ct)
    {
        // STORE-FR-001: a fix within 10 s, else null (the picker falls back to the last known position or A to Z)
        if (await CheckPermissionAsync(ct) != LocationPermission.Granted) return null;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        try
        {
            var point = await GetPositionAsync(timeout.Token);
            if (point is null) return null;
            lock (_gate) _lastKnown = point;
            return point;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

#if HAS_GEOLOCATOR
    private ValueTask<bool> RequestAccessAsync(CancellationToken ct) =>
        OnUiThreadAsync(async _ => await Geolocator.RequestAccessAsync() == GeolocationAccessStatus.Allowed, ct);

    private ValueTask<GeoPoint?> GetPositionAsync(CancellationToken ct) =>
        OnUiThreadAsync<GeoPoint?>(async token =>
        {
            _geolocator ??= new Geolocator { DesiredAccuracy = PositionAccuracy.Default };
            var position = await _geolocator.GetGeopositionAsync().AsTask(token);
            return new GeoPoint(position.Coordinate.Point.Position.Latitude, position.Coordinate.Point.Position.Longitude);
        }, ct);
#else
    private static ValueTask<bool> RequestAccessAsync(CancellationToken ct) => ValueTask.FromResult(false);

    private static ValueTask<GeoPoint?> GetPositionAsync(CancellationToken ct) => ValueTask.FromResult<GeoPoint?>(null);
#endif

    /// <summary>The OS state without prompting. Unknown on the browser until asked (the Permissions API is not used).</summary>
    private static LocationPermission PlatformPermission()
    {
#if __ANDROID__ || ANDROID
        var context = Android.App.Application.Context;
        if (context.GetSystemService(Android.Content.Context.LocationService) is Android.Locations.LocationManager manager)
        {
            var enabled = OperatingSystem.IsAndroidVersionAtLeast(28)
                ? manager.IsLocationEnabled
                : manager.IsProviderEnabled(Android.Locations.LocationManager.GpsProvider)
                  || manager.IsProviderEnabled(Android.Locations.LocationManager.NetworkProvider);
            if (!enabled) return LocationPermission.ServicesOff;
        }
        if (!OperatingSystem.IsAndroidVersionAtLeast(23)) return LocationPermission.Granted; // install-time permissions
        var fine = context.CheckSelfPermission(Android.Manifest.Permission.AccessFineLocation);
        var coarse = context.CheckSelfPermission(Android.Manifest.Permission.AccessCoarseLocation);
        return fine == Android.Content.PM.Permission.Granted || coarse == Android.Content.PM.Permission.Granted
            ? LocationPermission.Granted
            : LocationPermission.NotDetermined; // Android re-asks until "don't ask again": the session rule covers repeats
#elif __IOS__ || IOS
        if (!CoreLocation.CLLocationManager.LocationServicesEnabled) return LocationPermission.ServicesOff;
        using var manager = new CoreLocation.CLLocationManager();
        return manager.AuthorizationStatus switch
        {
            CoreLocation.CLAuthorizationStatus.AuthorizedAlways or CoreLocation.CLAuthorizationStatus.AuthorizedWhenInUse => LocationPermission.Granted,
            CoreLocation.CLAuthorizationStatus.Denied or CoreLocation.CLAuthorizationStatus.Restricted => LocationPermission.Denied,
            _ => LocationPermission.NotDetermined,
        };
#else
        return LocationPermission.NotDetermined;
#endif
    }

    /// <summary>Geolocator talks to the OS permission UI: run it on the UI thread (MVUX commands run in the background).</summary>
    private async ValueTask<T> OnUiThreadAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        if (services.GetService<Uno.Extensions.IDispatcher>() is { HasThreadAccess: false } dispatcher)
        {
            return await dispatcher.ExecuteAsync(async token => await action(token), ct);
        }
        return await action(ct);
    }
}
