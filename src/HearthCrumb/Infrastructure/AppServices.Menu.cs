using HearthCrumb.Presentation.Menu;

namespace HearthCrumb.Infrastructure;

/// <summary>Menu (002) presentation services. US-MENU-01.</summary>
internal static partial class AppServices
{
    static partial void AddMenu(IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<MenuSession>();
    }
}
