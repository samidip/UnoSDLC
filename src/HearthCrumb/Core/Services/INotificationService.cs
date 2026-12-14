using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Push registration (platform seam, PD-10). Owned by specs/005-order (data-model.md, F013).</summary>
public partial interface INotificationService
{
    Task<NotificationPermission> GetPermissionAsync();

    Task<NotificationPermission> RequestPermissionAsync();

    Task<PushRegistration?> RegisterAsync(CancellationToken ct);

    /// <summary>Raised when the customer taps an order notification (SC-ORDER-005).</summary>
    event EventHandler<OrderLink> NotificationOpened;
}
