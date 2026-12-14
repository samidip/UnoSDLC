using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Account;

/// <summary>Mock-mode container for the Account (006) mocks, clock frozen. US-ACCT-01.</summary>
public abstract class AccountFixture
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 7, 9, 0, 0, TimeSpan.FromHours(-8));

    protected ServiceProvider Sp = null!;
    protected MockControl Control = null!;
    protected MockAccountStore Store = null!;
    protected MockOutbox Outbox = null!;
    protected IIdentityService Identity = null!;

    [SetUp]
    public void SetUpContainer()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Mock" }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOfflineCache>(new NullCache());
        services.AddHearthCrumbData(config);
        Sp = services.BuildServiceProvider();
        Control = Sp.GetRequiredService<MockControl>();
        Control.SetNow(Now);
        Store = Sp.GetRequiredService<MockAccountStore>();
        Outbox = Sp.GetRequiredService<MockOutbox>();
        Identity = Sp.GetRequiredService<IIdentityService>();
    }

    [TearDown]
    public void TearDownContainer() => Sp.Dispose();

    private sealed class NullCache : IOfflineCache
    {
        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) => ValueTask.FromResult<Cached<T>?>(null);
        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default) => ValueTask.CompletedTask;
        public ValueTask RemoveAsync(string key, CancellationToken ct = default) => ValueTask.CompletedTask;
        public ValueTask ClearAsync(CancellationToken ct = default) => ValueTask.CompletedTask;
    }
}
