namespace HearthCrumb.Data.Mock;

/// <summary>Home (001) state of the mock world. US-HOME-01.</summary>
public sealed partial class MockControl
{
    /// <summary>
    /// Home keeps no mock overrides: its device state (dismissed announcements, cached content) lives in the offline cache,
    /// which <see cref="ResetDeviceStateAsync"/> has already cleared, and its scenarios use the Menu and Stores controls.
    /// </summary>
    partial void ResetHome()
    {
    }
}
