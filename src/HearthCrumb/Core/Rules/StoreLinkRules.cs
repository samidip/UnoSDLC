using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Which maps handoff to build (003 research R7).</summary>
public enum LinkTarget
{
    Android,
    Ios,
    Web,
}

/// <summary>Directions and dialer URIs (003 research R7). STORE-FR-009. Implemented by 003.</summary>
public static partial class StoreLinkRules
{
    /// <summary>STORE-FR-009.</summary>
    public static Uri DirectionsUri(Store store, LinkTarget target) => throw new NotImplementedException();

    /// <summary><c>tel:</c> URI with the E.164 number. STORE-FR-009.</summary>
    public static Uri CallUri(Store store) => throw new NotImplementedException();
}
