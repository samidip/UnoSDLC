namespace HearthCrumb.Services;

/// <summary>OS handoffs: maps, dialer, browser, clipboard (platform seam, F032, F044).</summary>
public partial interface ILauncherService
{
    /// <summary>True when the device can place a phone call (hides "Call" on Desktop/Web without a handler).</summary>
    bool CanCall { get; }

    ValueTask<bool> OpenUriAsync(Uri uri, CancellationToken ct = default);

    ValueTask CopyToClipboardAsync(string text, CancellationToken ct = default);
}
