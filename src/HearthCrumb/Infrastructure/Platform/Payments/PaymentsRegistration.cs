namespace HearthCrumb.Infrastructure.Platform.Payments;

/// <summary>
/// Payments platform seam (research R-01, plan Complexity Tracking): detects the device's payment platform so wallet
/// availability is data (<c>IPaymentService.GetAvailableMethodsAsync</c>), never a platform check in a page.
/// Apple Pay on iOS (and Mac Catalyst), Google Pay on Android and WebAssembly, no wallet on Desktop (Windows, macOS, Linux).
/// US-ORDER-01 S4 (WI-ORDER-01b). ORDER-FR-004.
/// </summary>
internal static class PaymentsRegistration
{
    /// <summary>The running platform. ORDER-FR-004.</summary>
    public static PaymentDevice DetectDevice() => new(
        OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst() ? PaymentPlatform.Ios
        : OperatingSystem.IsAndroid() ? PaymentPlatform.Android
        : OperatingSystem.IsBrowser() ? PaymentPlatform.WebAssembly
        : PaymentPlatform.Desktop);

    /// <summary>
    /// Registers the device for every data mode. Mock mode: <c>MockPaymentService</c> (AddOrderMock) reads it to offer the
    /// platform's wallets. Api mode: the native wallet services (GooglePayPaymentService, ApplePayPaymentService, T045/T046)
    /// and HostedCardPaymentService (T035) are not built; Api mode has no Order services yet (ServiceCollectionExtensions.Order).
    /// </summary>
    public static IServiceCollection AddPayments(this IServiceCollection services)
    {
        services.AddSingleton(DetectDevice());
        return services;
    }
}
