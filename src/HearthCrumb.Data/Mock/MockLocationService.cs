using HearthCrumb.Models;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Mock device location for US-STORE-01 (find stores near me), driven by <see cref="IMockControl.SetLocation"/>.
/// Behaves like the OS: <see cref="CheckPermissionAsync"/> never prompts; <see cref="RequestPermissionAsync"/> is the
/// "system prompt" (allowed when the mock device has a position, denied otherwise) and is a no-op once denied this
/// session. STORE-FR-001, STORE-FR-002.
/// </summary>
public sealed class MockLocationService(MockControl control) : ILocationService
{
    private readonly Lock _gate = new();
    private bool _deniedThisSession;
    private bool _grantedThisSession;
    private GeoPoint? _lastKnown;

    public bool DeniedThisSession
    {
        get { lock (_gate) return _deniedThisSession; }
    }

    public GeoPoint? LastKnownPosition
    {
        get { lock (_gate) return _lastKnown; }
    }

    public ValueTask<LocationPermission> CheckPermissionAsync(CancellationToken ct) => ValueTask.FromResult(Effective());

    public ValueTask<LocationPermission> RequestPermissionAsync(CancellationToken ct)
    {
        // STORE-FR-002: one OS prompt per session; a denial is final until the next session (US-STORE-01 S3)
        var current = Effective();
        if (current != LocationPermission.NotDetermined)
        {
            if (current == LocationPermission.Denied) lock (_gate) _deniedThisSession = true;
            return ValueTask.FromResult(current);
        }

        var allowed = control.DevicePosition is not null;
        lock (_gate)
        {
            if (allowed) _grantedThisSession = true;
            else _deniedThisSession = true;
        }
        return ValueTask.FromResult(allowed ? LocationPermission.Granted : LocationPermission.Denied);
    }

    public ValueTask<GeoPoint?> GetCurrentPositionAsync(CancellationToken ct)
    {
        // STORE-FR-001: only with permission; a fix becomes the last known position (offline distances)
        if (Effective() != LocationPermission.Granted || control.DevicePosition is not { } position)
            return ValueTask.FromResult<GeoPoint?>(null);
        lock (_gate) _lastKnown = position;
        return ValueTask.FromResult<GeoPoint?>(position);
    }

    /// <summary>A new mock session (device reset or SetLocation): forgets the session's answer and last fix.</summary>
    internal void ResetSession()
    {
        lock (_gate)
        {
            _deniedThisSession = false;
            _grantedThisSession = false;
            _lastKnown = null;
        }
    }

    private LocationPermission Effective()
    {
        lock (_gate)
        {
            if (_deniedThisSession) return LocationPermission.Denied;
            var state = control.LocationPermission;
            return state == LocationPermission.NotDetermined && _grantedThisSession ? LocationPermission.Granted : state;
        }
    }
}
