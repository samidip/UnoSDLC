using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HearthCrumb.Data;

/// <summary>
/// Registers the data layer for the configured <see cref="DataMode"/> (F018, F046). Each area hooks in by
/// implementing its partial methods in ServiceCollectionExtensions.&lt;Area&gt;.cs, so six specs never edit one file:
/// <c>Add&lt;Area&gt;Shared</c> (both modes), <c>Add&lt;Area&gt;Mock</c>, <c>Add&lt;Area&gt;Api</c>.
/// </summary>
public static partial class ServiceCollectionExtensions
{
    public static DataMode GetDataMode(this IConfiguration config) =>
        Enum.TryParse<DataMode>(config["DataMode"], ignoreCase: true, out var mode) ? mode : DataMode.Mock;

    public static IServiceCollection AddHearthCrumbData(this IServiceCollection services, IConfiguration config)
    {
        var mode = config.GetDataMode();
        services.TryAddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        AddHomeShared(services); AddMenuShared(services); AddStoresShared(services);
        AddCartShared(services); AddOrderShared(services); AddAccountShared(services);

        if (mode == DataMode.Mock)
        {
            services.AddSingleton<MockControl>();
            services.AddSingleton<IMockControl>(sp => sp.GetRequiredService<MockControl>());
            services.Replace(ServiceDescriptor.Singleton<IClock, MockClock>());
            services.Replace(ServiceDescriptor.Singleton<IConnectivity, MockConnectivity>());

            AddHomeMock(services); AddMenuMock(services); AddStoresMock(services);
            AddCartMock(services); AddOrderMock(services); AddAccountMock(services);
        }
        else
        {
            AddHomeApi(services); AddMenuApi(services); AddStoresApi(services);
            AddCartApi(services); AddOrderApi(services); AddAccountApi(services);
        }
        return services;
    }

    static partial void AddHomeShared(IServiceCollection services);
    static partial void AddMenuShared(IServiceCollection services);
    static partial void AddStoresShared(IServiceCollection services);
    static partial void AddCartShared(IServiceCollection services);
    static partial void AddOrderShared(IServiceCollection services);
    static partial void AddAccountShared(IServiceCollection services);

    static partial void AddHomeMock(IServiceCollection services);
    static partial void AddMenuMock(IServiceCollection services);
    static partial void AddStoresMock(IServiceCollection services);
    static partial void AddCartMock(IServiceCollection services);
    static partial void AddOrderMock(IServiceCollection services);
    static partial void AddAccountMock(IServiceCollection services);

    static partial void AddHomeApi(IServiceCollection services);
    static partial void AddMenuApi(IServiceCollection services);
    static partial void AddStoresApi(IServiceCollection services);
    static partial void AddCartApi(IServiceCollection services);
    static partial void AddOrderApi(IServiceCollection services);
    static partial void AddAccountApi(IServiceCollection services);
}
