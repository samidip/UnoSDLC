namespace HearthCrumb.Abstractions;

/// <summary>The only source of "now" in the app. Mock mode swaps in MockClock (F008, F015).</summary>
public interface IClock
{
    DateTimeOffset Now { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.Now;
}
