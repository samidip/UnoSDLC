namespace HearthCrumb.Presentation.Home;

/// <summary>
/// Home feature flags bound from the <c>Features</c> configuration section (task T001). Sections for stories not released yet
/// stay collapsed while their flag is off: WI-HOME-03 (R2), WI-HOME-04 and WI-HOME-05 (R3). US-HOME-01 needs no flag.
/// </summary>
public sealed class HomeOptions
{
    public const string Section = "Features";

    /// <summary>WI-HOME-03 "Your last order" card.</summary>
    public bool HomeReorder { get; set; }

    /// <summary>WI-HOME-04 announcements.</summary>
    public bool HomeAnnouncements { get; set; }

    /// <summary>WI-HOME-05 greeting and rewards snapshot.</summary>
    public bool HomeRewards { get; set; }
}
