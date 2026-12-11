using System.Collections.Concurrent;
using System.Globalization;
using Windows.ApplicationModel.Resources;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Code-side access to Strings/&lt;culture&gt;/Resources.resw. Names use the x:Uid dot convention
/// ("StoreStatus.OpenUntil.Format"); the resource loader may address them with '/' in place of any one dot, of every dot,
/// or verbatim, so each form is tried once and the one that resolves is cached.
/// </summary>
internal static class Strings
{
    private static readonly ResourceLoader Loader = ResourceLoader.GetForViewIndependentUse();
    private static readonly ConcurrentDictionary<string, string> Cache = new();

    public static string Get(string name) => Cache.GetOrAdd(name, static n =>
    {
        // Try every single-dot split (first, middle, last), then all dots, then verbatim.
        var candidates = new List<string>();
        for (var i = n.IndexOf('.'); i > 0; i = n.IndexOf('.', i + 1))
            candidates.Add(n[..i] + "/" + n[(i + 1)..]);
        candidates.Add(n.Replace('.', '/'));
        candidates.Add(n);
        foreach (var key in candidates)
        {
            var value = Loader.GetString(key);
            if (!string.IsNullOrEmpty(value)) return value;
        }
        return n; // visible key beats a silent blank (NFR-REL-02); the Layer 5 l10n pass flags it
    });

    public static string Format(string name, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(name), args);
}
