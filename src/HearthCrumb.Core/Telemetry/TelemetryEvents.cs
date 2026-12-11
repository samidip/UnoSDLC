namespace HearthCrumb.Telemetry;

/// <summary>
/// Event names, snake_case <c>&lt;area&gt;_&lt;object&gt;_&lt;action&gt;</c>. One partial file per area
/// (TelemetryEvents.&lt;Area&gt;.cs); the foundation owns only the cross-cutting events (F011, F040).
/// </summary>
public static partial class TelemetryEvents
{
    /// <summary>App launched; start of the cold-start measurement (NFR-PERF-01).</summary>
    public const string AppLaunched = "app_launch_started";

    /// <summary>First content shown after launch (NFR-PERF-01, SC-HOME-001).</summary>
    public const string AppContentShown = "app_content_shown";

    /// <summary>Navigation between top-level regions (NFR-PERF-02).</summary>
    public const string ShellTabSelected = "shell_tab_selected";

    /// <summary>Connectivity changed (NFR-REL-01).</summary>
    public const string AppConnectivityChanged = "app_connectivity_changed";

    /// <summary>Unhandled or surfaced error (NFR-REL-02).</summary>
    public const string AppErrorShown = "app_error_shown";
}
