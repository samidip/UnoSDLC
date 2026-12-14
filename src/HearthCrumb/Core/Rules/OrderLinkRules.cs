using System.Diagnostics.CodeAnalysis;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Order deep links: <c>https://app.hearthcrumb.example/order-status?t={token}</c> and
/// <c>hearthcrumb://order-status?t={token}</c> (research R-05). US-ORDER-02 S5. ORDER-FR-009.
/// </summary>
public static partial class OrderLinkRules
{
    public const string WebHost = "app.hearthcrumb.example";
    public const string Scheme = "hearthcrumb";
    public const string Path = "order-status";

    /// <summary>Minimum token length (≥ 128 bits, base64url ≈ 22 chars). ORDER-FR-009.</summary>
    public const int MinTokenLength = 22;

    /// <summary>ORDER-FR-009.</summary>
    public static bool TryParse(Uri uri, [NotNullWhen(true)] out OrderLink? link)
    {
        // ORDER-FR-009
        link = null;
        if (!uri.IsAbsoluteUri) return false;
        bool pathOk;
        if (uri.Scheme == Uri.UriSchemeHttps && string.Equals(uri.Host, WebHost, StringComparison.OrdinalIgnoreCase))
            pathOk = uri.AbsolutePath.Trim('/') == Path;
        else if (string.Equals(uri.Scheme, Scheme, StringComparison.OrdinalIgnoreCase))
            pathOk = string.Equals(uri.Host, Path, StringComparison.OrdinalIgnoreCase) && uri.AbsolutePath.Trim('/').Length == 0;
        else
            return false;
        if (!pathOk) return false;

        var token = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2 && p[0] == "t")
            .Select(p => Uri.UnescapeDataString(p[1]))
            .FirstOrDefault();
        if (token is null || token.Length < MinTokenLength || !token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) return false;

        link = new OrderLink(token, null);
        return true;
    }

    /// <summary>ORDER-FR-009.</summary>
    public static Uri BuildStatusUri(string statusToken) =>
        new($"https://{WebHost}/{Path}?t={Uri.EscapeDataString(statusToken)}"); // ORDER-FR-009
}
