namespace HearthCrumb.Infrastructure;

/// <summary>
/// App-project service registration hooks (platform seams, presentation services such as CartBadgeModel).
/// Each area implements its partial method in Infrastructure/AppServices.&lt;Area&gt;.cs, so no area edits App.xaml.cs.
/// The data layer has the same pattern in HearthCrumb.Data.ServiceCollectionExtensions.
/// </summary>
internal static partial class AppServices
{
    public static IServiceCollection AddAreaAppServices(this IServiceCollection services, IConfiguration config)
    {
        AddHome(services, config);
        AddMenu(services, config);
        AddStores(services, config);
        AddCart(services, config);
        AddOrder(services, config);
        AddAccount(services, config);
        return services;
    }

    static partial void AddHome(IServiceCollection services, IConfiguration config);
    static partial void AddMenu(IServiceCollection services, IConfiguration config);
    static partial void AddStores(IServiceCollection services, IConfiguration config);
    static partial void AddCart(IServiceCollection services, IConfiguration config);
    static partial void AddOrder(IServiceCollection services, IConfiguration config);
    static partial void AddAccount(IServiceCollection services, IConfiguration config);
}
