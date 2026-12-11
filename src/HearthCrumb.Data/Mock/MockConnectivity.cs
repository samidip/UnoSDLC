using HearthCrumb.Abstractions;

namespace HearthCrumb.Data.Mock;

/// <summary>Online unless MockControl.SetOffline(true). Used in Mock data mode.</summary>
public sealed class MockConnectivity : IConnectivity
{
    private readonly IMockControl _control;
    private bool _last;

    public MockConnectivity(IMockControl control)
    {
        _control = control;
        _last = IsOnline;
        control.Changed += (_, _) =>
        {
            var now = IsOnline;
            if (now == _last) return;
            _last = now;
            Changed?.Invoke(this, now);
        };
    }

    public bool IsOnline => !_control.IsOffline;

    public event EventHandler<bool>? Changed;
}
