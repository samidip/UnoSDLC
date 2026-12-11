namespace HearthCrumb.Models;

/// <summary>Location permission state reported by <c>ILocationService</c>. STORE-FR-002.</summary>
public enum LocationPermission
{
    NotDetermined,
    Granted,
    Denied,
    ServicesOff,
    Unsupported,
}
