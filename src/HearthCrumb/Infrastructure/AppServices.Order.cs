using HearthCrumb.Abstractions;
using HearthCrumb.Infrastructure.Platform.Payments;
using HearthCrumb.Presentation.Orders;

namespace HearthCrumb.Infrastructure;

/// <summary>
/// Order (005) app services: checkout reconciliation at startup (F045 order 300; US-ORDER-01 S7, NFR-REL-03) and the payments
/// platform seam (US-ORDER-01 S4, WI-ORDER-01b).
/// </summary>
internal static partial class AppServices
{
    static partial void AddOrder(IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<PendingAttemptReconciler>();
        services.AddSingleton<IStartupTask>(sp => sp.GetRequiredService<PendingAttemptReconciler>());
        services.AddPayments();
    }
}
