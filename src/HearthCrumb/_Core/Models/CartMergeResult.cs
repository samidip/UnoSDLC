using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>Result of merging a Guest Cart into a Member Cart on sign-in (US-CART-03 S3). CART-FR-009.</summary>
public sealed record CartMergeResult(
    Cart Cart,
    int CombinedLines,
    int AddedLines,
    IImmutableList<string> CappedItemNames,
    IImmutableList<string> DroppedItemNames)
{
    /// <summary>True when the Guest Cart contributed anything the customer should be told about.</summary>
    public bool HasChanges => CombinedLines > 0 || AddedLines > 0 || CappedItemNames.Count > 0 || DroppedItemNames.Count > 0;

    /// <summary>
    /// The <see cref="CartNoticeKind.Merged"/> notice summarizing the merge (US-CART-03 S3, task T049). Args, in order: combined line
    /// count, added line count, capped item names, dropped item names (names joined with ", "; empty when none).
    /// </summary>
    public CartNotice ToNotice(DateTimeOffset now) => new(
        Guid.NewGuid(),
        CartNoticeKind.Merged,
        ImmutableList.Create(
            CombinedLines.ToString(System.Globalization.CultureInfo.InvariantCulture),
            AddedLines.ToString(System.Globalization.CultureInfo.InvariantCulture),
            string.Join(", ", CappedItemNames),
            string.Join(", ", DroppedItemNames)),
        now);
}
