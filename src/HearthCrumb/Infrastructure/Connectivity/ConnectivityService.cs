using HearthCrumb.Abstractions;
using Windows.Networking.Connectivity;

namespace HearthCrumb.Infrastructure.Connectivity;

/// <summary>
/// F030: OS network state via NetworkInformation. Where a platform can't report it (no profile), the app assumes
/// online and lets requests fail into ErrorState, rather than blocking the customer offline by mistake.
/// </summary>
public sealed class ConnectivityService : IConnectivity
{
    private bool _last;

    public ConnectivityService()
    {
        _last = IsOnline;
        try
        {
            NetworkInformation.NetworkStatusChanged += _ =>
            {
                var now = IsOnline;
                if (now == _last) return;
                _last = now;
                Changed?.Invoke(this, now);
            };
        }
        catch (NotImplementedException)
        {
        }
    }

    public bool IsOnline
    {
        get
        {
            try
            {
                var profile = NetworkInformation.GetInternetConnectionProfile();
                return profile is null || profile.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.InternetAccess;
            }
            catch (NotImplementedException)
            {
                return true;
            }
        }
    }

    public event EventHandler<bool>? Changed;
}
