using HearthCrumb.Abstractions;

namespace HearthCrumb.Data.Mock;

/// <summary>Real time unless MockControl.SetNow froze it (F015).</summary>
public sealed class MockClock(IMockControl control) : IClock
{
    public DateTimeOffset Now => control.NowOverride ?? DateTimeOffset.Now;
}
