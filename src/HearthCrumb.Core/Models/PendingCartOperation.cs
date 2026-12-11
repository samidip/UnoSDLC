using System.ComponentModel.DataAnnotations;

namespace HearthCrumb.Models;

/// <summary>
/// One queued offline Cart mutation (outbox, research R4), persisted under <c>cart/outbox</c>.
/// <see cref="OperationId"/> is sent as the <c>Idempotency-Key</c>. CART-FR-008, CART-FR-015, D-09.
/// </summary>
/// <param name="LineId">Target line for update/remove/restore.</param>
/// <param name="Payload">The line as it was after the local mutation (add/update/restore).</param>
/// <param name="BaseUpdatedAt">The line or Cart <c>UpdatedAt</c> the operation was based on (sent as <c>baseUpdatedAt</c>).</param>
public sealed partial record PendingCartOperation(
    [property: System.ComponentModel.DataAnnotations.Key] Guid OperationId,
    CartOperationKind Kind,
    Guid? LineId,
    CartLine? Payload,
    DateTimeOffset BaseUpdatedAt);

/// <summary>Line operations the outbox replays; one per cart-api.yaml line endpoint.</summary>
public enum CartOperationKind
{
    /// <summary><c>POST /carts/me/lines</c>.</summary>
    AddLine,
    /// <summary><c>PATCH /carts/me/lines/{lineId}</c> (quantity, options, note).</summary>
    UpdateLine,
    /// <summary><c>DELETE /carts/me/lines/{lineId}</c>.</summary>
    RemoveLine,
    /// <summary><c>PUT /carts/me/lines/{lineId}</c> (undo).</summary>
    RestoreLine,
}
