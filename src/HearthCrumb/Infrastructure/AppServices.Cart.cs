using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Services;

namespace HearthCrumb.Infrastructure;

/// <summary>
/// Cart (004) app services. US-CART-01: the CartBadge model and the startup task that restores the device Cart
/// (CART-FR-007) and feeds the header count (<c>MainModel.CartCount</c>).
/// </summary>
internal static partial class AppServices
{
    static partial void AddCart(IServiceCollection services, IConfiguration config)
    {
        // Created per CartBadge from its region's services (it needs that region's INavigator for "View cart").
        services.AddTransient<CartBadgeModel>();
        services.AddSingleton<IStartupTask, CartStartupTask>();
    }
}

/// <summary>Restores the device Cart before Main is shown and wires the header count. US-CART-01 S3, CART-FR-007.</summary>
internal sealed class CartStartupTask(IServiceProvider services, ILogger<CartStartupTask> logger) : IStartupTask
{
    /// <summary>After session restore (200), before checkout reconciliation (300).</summary>
    public int Order => 250;

    public async ValueTask RunAsync(CancellationToken ct)
    {
        var cart = services.GetService<ICartService>();
        if (cart is null)
        {
            logger.LogWarning("No ICartService registered for this data mode; the cart badge shows 0");
            return;
        }
        CartShellServices.Initialize(cart, services.GetRequiredService<IMessenger>());
        await cart.GetCartAsync(ct);
    }
}
