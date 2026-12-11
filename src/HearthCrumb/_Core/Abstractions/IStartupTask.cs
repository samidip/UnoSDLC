namespace HearthCrumb.Abstractions;

/// <summary>
/// Runs in order before Main is shown (F045): record launch time (001), restore session (006),
/// reconcile unfinished checkouts (005), route a pending deep link (005).
/// </summary>
public interface IStartupTask
{
    /// <summary>Lower runs first. Foundation order: 100 launch time, 200 session, 300 checkout, 400 deep link.</summary>
    int Order { get; }

    ValueTask RunAsync(CancellationToken ct);
}
