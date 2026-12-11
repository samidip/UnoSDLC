using HearthCrumb.Services;

namespace HearthCrumb.Infrastructure.Platform;

/// <summary>F032: no-op default. 005 (receipts) implements share sheet / save-print per platform.</summary>
public sealed class ShareService(ILogger<ShareService> logger) : IShareService
{
    public ValueTask ShareLinkAsync(Uri link, string title, CancellationToken ct = default)
    {
        logger.LogInformation("Share requested for {Link} (no-op until 005)", link);
        return ValueTask.CompletedTask;
    }

    public ValueTask SaveOrPrintAsync(string fileName, string contentType, byte[] content, CancellationToken ct = default)
    {
        logger.LogInformation("Save/print requested for {File} (no-op until 005)", fileName);
        return ValueTask.CompletedTask;
    }
}
