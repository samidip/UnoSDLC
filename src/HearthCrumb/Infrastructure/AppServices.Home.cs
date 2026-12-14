using HearthCrumb.Presentation.Home;

namespace HearthCrumb.Infrastructure;

/// <summary>Home (001) presentation services: feature flags (task T001). US-HOME-01.</summary>
internal static partial class AppServices
{
    static partial void AddHome(IServiceCollection services, IConfiguration config)
    {
        services.Configure<HomeOptions>(config.GetSection(HomeOptions.Section));
    }
}
