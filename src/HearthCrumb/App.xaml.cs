using System.Diagnostics.CodeAnalysis;
using HearthCrumb.Abstractions;
using HearthCrumb.Data;
using HearthCrumb.Infrastructure;
using HearthCrumb.Infrastructure.Authentication;
using HearthCrumb.Infrastructure.Cache;
using HearthCrumb.Infrastructure.Connectivity;
using HearthCrumb.Infrastructure.Platform;
using HearthCrumb.Infrastructure.Telemetry;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;
using Uno.Resizetizer;

namespace HearthCrumb;

/// <summary>F019: host builder: configuration, logging, localization, storage, HTTP, authentication, data mode, navigation.</summary>
public partial class App : Application
{
    public App() => InitializeComponent();

    protected Window? MainWindow { get; private set; }

    protected IHost? Host { get; private set; }

    /// <summary>Root navigation-scope services, for controls on pushed pages where no region provider is found (DV-11).</summary>
    internal static IServiceProvider? RootServices { get; private set; }

    /// <summary>Root navigator (the root scope does not register <see cref="INavigator"/>; found in I1).</summary>
    internal static INavigator? RootNavigator { get; private set; }

    [SuppressMessage("Trimming", "IL2026", Justification = "Uno.Extensions configuration and navigation are used as the template does.")]
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var builder = this.CreateBuilder(args)
            .UseToolkitNavigation()
            .Configure(host => host
#if DEBUG
                .UseEnvironment(Environments.Development)
#endif
                .UseLogging(configure: (context, logBuilder) => logBuilder
                    .SetMinimumLevel(context.HostingEnvironment.IsDevelopment() ? LogLevel.Information : LogLevel.Warning)
                    .CoreLogLevel(LogLevel.Warning)
#if DEBUG
                    .AddFilter("Uno.Extensions.Navigation", LogLevel.Debug)
#endif
                    ,
                    enableUnoLogging: true)
                .UseConfiguration(configure: configBuilder => configBuilder
                    .EmbeddedSource<App>()
                    .Section<AppConfig>())
                .UseLocalization()
                // US-ACCT-06 Appearance: IThemeService applies Light/Dark/System and restores the saved choice at launch.
                .UseThemeSwitching()
                .UseSerialization()
                .UseStorage()
                .UseHttp((context, services) =>
                {
#if DEBUG
                    services.AddTransient<DelegatingHandler, DebugHttpHandler>();
#endif
                })
                // 006 replaces this placeholder with the IIdentityService-backed provider. Guests can browse and order
                // without signing in, so nothing navigates on auth state at I0.
                .UseAuthentication(auth => auth.AddCustom(custom => custom
                    .Login((sp, dispatcher, credentials, ct) => ValueTask.FromResult<IDictionary<string, string>?>(default))
                    .Refresh((sp, tokens, ct) => ValueTask.FromResult<IDictionary<string, string>?>(default)),
                    name: "CustomAuth"))
                .ConfigureServices((context, services) =>
                {
                    // Cross-cutting foundation services (F029–F032, F043, F045)
                    services.AddSingleton<IClock, SystemClock>();
                    services.AddSingleton<IConnectivity, ConnectivityService>();
                    services.AddSingleton<IOfflineCache, OfflineCache>();
                    services.AddSingleton<IAnalyticsConsent, AnalyticsConsent>();
                    services.AddSingleton<ITelemetry, LoggingTelemetry>();
                    services.AddSingleton<ISecureStorage, SecureStorage>();
                    services.AddSingleton<ILauncherService, LauncherService>();
                    services.AddSingleton<IShareService, ShareService>();
                    services.AddSingleton<LaunchTimeStartupTask>();
                    services.AddSingleton<IStartupTask>(sp => sp.GetRequiredService<LaunchTimeStartupTask>());
                    services.AddSingleton<StartupPipeline>();

                    // Data layer for the configured DataMode (F018). Mock mode swaps IClock and IConnectivity.
                    services.AddHearthCrumbData(context.Configuration);

                    // Per-area app services (Infrastructure/AppServices.<Area>.cs)
                    services.AddAreaAppServices(context.Configuration);
                })
                .UseNavigation(ReactiveViewModelMappings.ViewModelMappings, AppRoutes.Register));

        MainWindow = builder.Window;
#if DEBUG
        MainWindow.UseStudio();
#endif
        MainWindow.SetWindowIcon();

        Host = await builder.NavigateAsync<Shell>(initialNavigate: async (services, navigator) =>
        {
            RootServices = services;
            RootNavigator = navigator;
            // F045: the splash stays up while the startup pipeline runs, then Main (default tab Home) is shown.
            try
            {
                await services.GetRequiredService<StartupPipeline>().RunAsync();
            }
            catch (Exception ex)
            {
                // Never leave the customer on the splash (NFR-REL-02): log and continue to Main.
                services.GetRequiredService<ILogger<App>>().LogError(ex, "Startup pipeline could not run");
            }
            await navigator.NavigateRouteAsync(this, "Main", qualifier: Qualifiers.ClearBackStack);
        });
    }
}
