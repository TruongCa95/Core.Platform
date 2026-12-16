using BuildingBlocks.Authorization.Enforcement;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// Phase 2 (§4.2/§4.3) with a hand-moved clock: decisions only under a version confirmed less than V ago, and the
/// exact behaviour when grants change or the Auth service is unreachable.
/// </summary>
public sealed class AuthorizationContextProviderTests
{
    private static readonly TimeSpan V = TimeSpan.FromSeconds(5);
    private const string Tenant = "tenant-a";
    private static readonly Guid Alice = Guid.Parse("0a000000-0000-0000-0000-00000000000a");

    private readonly FakeAuthorizationSource _source = new();
    private readonly ManualClock _clock = new();

    private Task<AuthorizationContextSnapshot> Get(AuthorizationContextProvider provider, Guid? user = null, string tenant = Tenant, TimeSpan? maxAge = null)
    {
        var id = user ?? Alice;
        return provider.GetAsync(tenant, id, SecuredApiFactory.Token(tenantId: tenant, subject: id.ToString()), maxAge ?? V, CancellationToken.None);
    }

    [Fact]
    public async Task ARevocationDeniesWithinV()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS", "TIMESHEET.VIEW");
        Assert.True((await Get(provider)).Has("TIMESHEET.VIEW"));

        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS"); // revoked: version 2
        _clock.Advance(V - TimeSpan.FromMilliseconds(1));
        Assert.True((await Get(provider)).Has("TIMESHEET.VIEW")); // still inside the window

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var after = await Get(provider);
        Assert.Equal(2, after.Version);
        Assert.False(after.Has("TIMESHEET.VIEW"));
    }

    [Fact]
    public async Task ANewGrantAllowsWithinV()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        Assert.False((await Get(provider)).Has("TIMESHEET.VIEW"));

        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS", "TIMESHEET.VIEW");
        _clock.Advance(V);
        Assert.True((await Get(provider)).Has("TIMESHEET.VIEW"));
    }

    [Fact]
    public async Task UnreachableAuthServiceDeniesNoLaterThanVAfterTheLastCheck()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        await Get(provider); // version confirmed at T

        _source.Unreachable = true;
        _clock.Advance(V - TimeSpan.FromMilliseconds(1));
        Assert.True((await Get(provider)).Has("TIMESHEET.ACCESS")); // cached context, version confirmed < V ago

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        await Assert.ThrowsAsync<AuthorizationUnavailableException>(() => Get(provider)); // T + V: denied, cache or not
        _clock.Advance(TimeSpan.FromMinutes(1));
        await Assert.ThrowsAsync<AuthorizationUnavailableException>(() => Get(provider)); // never a grace period
    }

    [Fact]
    public async Task ServiceResumesWhenTheAuthServiceIsBackAndReusesMatchingContexts()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        await Get(provider);
        _source.Unreachable = true;
        _clock.Advance(V);
        await Assert.ThrowsAsync<AuthorizationUnavailableException>(() => Get(provider));

        _source.Unreachable = false;
        var contextCalls = _source.ContextCalls;
        Assert.True((await Get(provider)).Has("TIMESHEET.ACCESS"));
        Assert.Equal(contextCalls, _source.ContextCalls); // same version: the cached context is reused
    }

    [Fact]
    public async Task AFailedVersionCheckNeverFallsBackToTheOldVersion()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        await Get(provider);
        _clock.Advance(V);
        _source.Unreachable = true;

        await Assert.ThrowsAsync<AuthorizationUnavailableException>(() => provider.GetConfirmedVersionAsync(Tenant, V, CancellationToken.None));
    }

    [Fact]
    public async Task OnlyOneVersionCallIsInFlightPerTenant()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.SetVersion(Tenant, 7);
        _source.HoldVersion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiting = Enumerable.Range(0, 25).Select(_ => provider.GetConfirmedVersionAsync(Tenant, V, CancellationToken.None)).ToList();
        await Task.Delay(50);
        _source.HoldVersion.SetResult();
        var versions = await Task.WhenAll(waiting);

        Assert.All(versions, v => Assert.Equal(7, v));
        Assert.Equal(1, _source.VersionCalls);
    }

    [Fact]
    public async Task AForcedCheckAlwaysAsksTheAuthService()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        await Get(provider);
        var calls = _source.VersionCalls;

        await Get(provider, maxAge: TimeSpan.Zero);
        await Get(provider, maxAge: TimeSpan.Zero);
        Assert.Equal(calls + 2, _source.VersionCalls);
    }

    [Fact]
    public async Task AContextOlderThanTheConfirmedVersionIsRefused()
    {
        var source = new StaleSource();
        var provider = new AuthorizationContextProvider(source, _clock,
            new StaticMonitor(new PolicyEnforcementOptions()),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthorizationContextProvider>.Instance);
        await Assert.ThrowsAsync<AuthorizationUnavailableException>(() =>
            provider.GetAsync(Tenant, Alice, SecuredApiFactory.Token(subject: Alice.ToString()), V, CancellationToken.None));
    }

    [Fact]
    public async Task AVersionThatGoesBackwardsConfirmsNothing()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.SetVersion(Tenant, 9);
        Assert.Equal(9, await provider.GetConfirmedVersionAsync(Tenant, V, CancellationToken.None));

        _source.SetVersion(Tenant, 3);
        await Assert.ThrowsAsync<AuthorizationUnavailableException>(() => provider.GetConfirmedVersionAsync(Tenant, TimeSpan.Zero, CancellationToken.None));
    }

    [Fact]
    public async Task CacheKeysSeparateTenantsAndUsers()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        var bob = Guid.NewGuid();
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        _source.Grant(Tenant, bob, "PAYROLL.ACCESS");
        _source.Grant("tenant-b", Alice, "STUDENT.ACCESS");

        Assert.True((await Get(provider)).Has("TIMESHEET.ACCESS"));
        var bobs = await Get(provider, bob);
        Assert.True(bobs.Has("PAYROLL.ACCESS"));
        Assert.False(bobs.Has("TIMESHEET.ACCESS"));
        var otherTenant = await Get(provider, tenant: "tenant-b");
        Assert.True(otherTenant.Has("STUDENT.ACCESS"));
        Assert.False(otherTenant.Has("TIMESHEET.ACCESS"));
    }

    [Fact]
    public async Task CachesStayWithinTheirSizeLimits()
    {
        var provider = ProviderFactory.Create(_source, _clock, o => { o.MaxCachedContexts = 10; o.MaxCachedTenants = 5; });
        for (var i = 0; i < 60; i++)
        {
            var user = Guid.NewGuid();
            var tenant = "tenant-" + (i % 20);
            _source.Grant(tenant, user, "TIMESHEET.ACCESS");
            await Get(provider, user, tenant);
        }
        Assert.InRange(provider.CachedContextCount, 1, 10);
        Assert.InRange(provider.CachedTenantCount, 1, 5);
    }

    [Fact]
    public async Task AnInactiveUserGetsAnInactiveContext()
    {
        var provider = ProviderFactory.Create(_source, _clock);
        _source.Grant(Tenant, Alice, "TIMESHEET.ACCESS");
        _source.Deactivate(Tenant, Alice);
        var context = await Get(provider);
        Assert.False(context.IsActive);
        Assert.False(context.Has("TIMESHEET.ACCESS"));
    }

    private sealed class StaleSource : IAuthorizationContextSource
    {
        public Task<long> GetTenantVersionAsync(string tenantId, CancellationToken cancellationToken) => Task.FromResult(5L);

        public Task<AuthorizationContextSnapshot> GetContextAsync(string subjectToken, CancellationToken cancellationToken) =>
            Task.FromResult(new AuthorizationContextSnapshot(Tenant, Alice, 4, true, true,
                new HashSet<string> { "TIMESHEET.ACCESS" }, Array.Empty<string>()));
    }

    private sealed class StaticMonitor : Microsoft.Extensions.Options.IOptionsMonitor<PolicyEnforcementOptions>
    {
        public StaticMonitor(PolicyEnforcementOptions value) => CurrentValue = value;
        public PolicyEnforcementOptions CurrentValue { get; }
        public PolicyEnforcementOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<PolicyEnforcementOptions, string?> listener) => null;
    }
}
