namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Route registration for the Order area (F024). Orders is the tab root; Checkout, OrderConfirmation and OrderStatus
/// are pushed pages. US-ORDER-01, US-ORDER-02.
/// </summary>
internal static class OrderRoutes
{
    public static void RegisterOrderRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(
            new ViewMap<OrdersPage, OrdersModel>(),
            // Cart (004) navigates by name, with or without the Cart as data; the model revalidates the Cart itself.
            new DataViewMap<CheckoutPage, CheckoutModel, Cart>(),
            new DataViewMap<OrderConfirmationPage, OrderConfirmationModel, Order>(),
            new DataViewMap<OrderStatusPage, OrderStatusModel, OrderLink>());

        app.Regions.Add(new RouteMap("Orders", View: views.FindByViewModel<OrdersModel>()));
        app.Pages.Add(new RouteMap("Checkout", View: views.FindByViewModel<CheckoutModel>()));
        app.Pages.Add(new RouteMap("OrderConfirmation", View: views.FindByViewModel<OrderConfirmationModel>()));
        app.Pages.Add(new RouteMap("OrderStatus", View: views.FindByViewModel<OrderStatusModel>()));
    }
}
