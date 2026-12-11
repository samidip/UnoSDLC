using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;

namespace HearthCrumb.Models;

/// <summary>A pending customer-facing Cart notice, localized via x:Uid <c>Cart.Notice.&lt;Kind&gt;</c> with <see cref="Args"/>. Key: <see cref="NoticeId"/>.</summary>
public sealed partial record CartNotice(
    [property: System.ComponentModel.DataAnnotations.Key] Guid NoticeId,
    CartNoticeKind Kind,
    IImmutableList<string> Args,
    DateTimeOffset CreatedAt);

/// <summary>Kinds of Cart notice.</summary>
public enum CartNoticeKind
{
    Merged,
    Expired,
    PriceChanged,
    StoreChanged,
    SyncConflict,
    PromoRemoved,
    LineLimitReached,
    CartLimitReached,
}
