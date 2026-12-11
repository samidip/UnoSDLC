using HearthCrumb.Abstractions;

namespace HearthCrumb.Infrastructure;

/// <summary>F045 step 100: records the launch time used by the cold-start measurement (SC-HOME-001). 001 reads it.</summary>
public sealed class LaunchTimeStartupTask(IClock clock) : IStartupTask
{
    public int Order => 100;

    public DateTimeOffset? LaunchedAt { get; private set; }

    public ValueTask RunAsync(CancellationToken ct)
    {
        LaunchedAt = clock.Now;
        return ValueTask.CompletedTask;
    }
}
