namespace HearthCrumb.Abstractions;

/// <summary>Online/offline state. Screens show the OfflineBanner while offline (NFR-REL-01, F009).</summary>
public interface IConnectivity
{
    bool IsOnline { get; }

    event EventHandler<bool>? Changed;
}
