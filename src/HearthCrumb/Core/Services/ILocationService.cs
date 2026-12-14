using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Location permission state and current position (platform seam, FCR-02). Owned by specs/003-stores (data-model.md, F013).</summary>
public partial interface ILocationService
{
    bool DeniedThisSession { get; }

    GeoPoint? LastKnownPosition { get; }

    /// <summary>Never prompts. STORE-FR-002.</summary>
    ValueTask<LocationPermission> CheckPermissionAsync(CancellationToken ct);

    /// <summary>OS prompt; no-op when <see cref="DeniedThisSession"/>. STORE-FR-002.</summary>
    ValueTask<LocationPermission> RequestPermissionAsync(CancellationToken ct);

    /// <summary>10 s timeout → null. STORE-FR-001.</summary>
    ValueTask<GeoPoint?> GetCurrentPositionAsync(CancellationToken ct);
}
