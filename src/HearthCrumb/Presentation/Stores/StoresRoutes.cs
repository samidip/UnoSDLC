namespace HearthCrumb.Presentation.Stores;

/// <summary>
/// Route registration for the Stores area (F024). <c>StorePicker</c> is a pushed page that returns the chosen
/// <see cref="Store"/> (US-STORE-02): callers use <c>NavigateRouteForResultAsync&lt;Store&gt;("StorePicker")</c>.
/// StoreDetail (store details story) is registered in I5.
/// </summary>
internal static class StoresRoutes
{
    public static void RegisterStoresRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(new ResultDataViewMap<StorePickerPage, StorePickerModel, Store>());
        app.Pages.Add(new RouteMap("StorePicker", View: views.FindByResultData<Store>()));
    }
}
