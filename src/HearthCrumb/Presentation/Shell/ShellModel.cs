using HearthCrumb.Abstractions;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation;

/// <summary>View model of the root route "" (F021).</summary>
public sealed class ShellModel
{
}

/// <summary>
/// F045: runs every registered <see cref="IStartupTask"/> in <see cref="IStartupTask.Order"/> before Main is shown
/// (launch time 100, session restore 200, checkout reconciliation 300, deep-link routing 400). A failing task is
/// logged and reported, never fatal: the customer still gets the app (NFR-REL-02).
/// </summary>
public sealed class StartupPipeline(IEnumerable<IStartupTask> tasks, ITelemetry telemetry, ILogger<StartupPipeline> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        telemetry.Track(TelemetryEvents.AppLaunched);
        foreach (var task in tasks.OrderBy(t => t.Order))
        {
            try
            {
                await task.RunAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Startup task {Task} failed", task.GetType().Name);
                telemetry.TrackError(TelemetryEvents.AppErrorShown, ex, new Dictionary<string, object?> { ["startup_task"] = task.GetType().Name });
            }
        }
    }
}
