using HearthCrumb.Services;
using Windows.ApplicationModel.DataTransfer;

namespace HearthCrumb.Infrastructure.Platform;

/// <summary>F032 / F044: default launcher on every target (Uno's Launcher and Clipboard). Platform-specific variants replace it.</summary>
public sealed class LauncherService : ILauncherService
{
    public bool CanCall => OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    public async ValueTask<bool> OpenUriAsync(Uri uri, CancellationToken ct = default) =>
        await Windows.System.Launcher.LaunchUriAsync(uri);

    public ValueTask CopyToClipboardAsync(string text, CancellationToken ct = default)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
        return ValueTask.CompletedTask;
    }
}
