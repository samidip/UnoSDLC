namespace HearthCrumb.Models;

/// <summary>
/// Return wrapper of <c>IContentService</c>: the content, when it was fetched, and whether it came from the offline cache
/// (HOME-FR-011, D-09). Stands in for a foundation cache-through helper until FCR-01 lands. US-HOME-01.
/// </summary>
public sealed record CachedContent<T>(T Value, DateTimeOffset LastUpdated, bool IsFromCache);
