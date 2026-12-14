namespace HearthCrumb.Services;

/// <summary>Share sheet on mobile; save or print on Desktop and Web (platform seam, F032, F044).</summary>
public partial interface IShareService
{
    ValueTask ShareLinkAsync(Uri link, string title, CancellationToken ct = default);

    ValueTask SaveOrPrintAsync(string fileName, string contentType, byte[] content, CancellationToken ct = default);
}
