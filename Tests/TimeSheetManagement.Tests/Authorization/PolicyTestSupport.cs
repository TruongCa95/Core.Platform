using System.Collections.Concurrent;
using BuildingBlocks.Authorization.Enforcement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using TimeSheetManagement.Tests.Security;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>
/// Stands in for the Auth service's internal API: per-tenant versions and per-user grants the test controls, call
/// counters, and switches to fail or to change state at a given call.
/// </summary>
public sealed class FakeAuthorizationSource : IAuthorizationContextSource
{
    private readonly object _gate = new();
    private readonly Dictionary<string, long> _versions = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Tenant, Guid User), HashSet<string>> _grants = new();
    private readonly HashSet<Guid> _inactive = new();
    private int _versionCalls;
    private int _contextCalls;

    /// <summary>When set, every call throws (the Auth service is unreachable).</summary>
    public volatile bool Unreachable;

    /// <summary>When set, the subject token is refused (400 from the Auth service).</summary>
    public volatile bool RejectSubject;

    /// <summary>Delays the version answer until this completes (to observe concurrent callers).</summary>
    public TaskCompletionSource? HoldVersion;

    /// <summary>Called with the 1-based number of each version call, before it is answered.</summary>
    public Action<int>? OnVersionCall;

    /// <summary>
    /// Grants for a user the test configured nothing for. The baseline security tests use every catalog permission,
    /// so they test the layers underneath; the Phase 2 tests use none (nothing granted means nothing allowed).
    /// </summary>
    public Func<IEnumerable<string>>? DefaultGrants;

    public int VersionCalls => Volatile.Read(ref _versionCalls);
    public int ContextCalls => Volatile.Read(ref _contextCalls);

    public void Reset()
    {
        lock (_gate)
        {
            // Versions keep growing across resets, as they do in the Auth service: the provider rejects a version
            // that goes backwards.
            foreach (var tenant in _versions.Keys.ToList()) _versions[tenant]++;
            _grants.Clear();
            _inactive.Clear();
        }
        Unreachable = false;
        RejectSubject = false;
        HoldVersion = null;
        OnVersionCall = null;
        Interlocked.Exchange(ref _versionCalls, 0);
        Interlocked.Exchange(ref _contextCalls, 0);
    }

    /// <summary>Replaces the user's grants and increments the tenant's version, like an administrator's change.</summary>
    public void Grant(string tenantId, Guid userId, params string[] permissions)
    {
        lock (_gate)
        {
            _grants[(tenantId, userId)] = new HashSet<string>(permissions, StringComparer.Ordinal);
            _versions[tenantId] = Version(tenantId) + 1;
        }
    }

    public void Deactivate(string tenantId, Guid userId)
    {
        lock (_gate)
        {
            _inactive.Add(userId);
            _versions[tenantId] = Version(tenantId) + 1;
        }
    }

    public void SetVersion(string tenantId, long version)
    {
        lock (_gate) _versions[tenantId] = version;
    }

    public long Version(string tenantId)
    {
        lock (_gate) return _versions.TryGetValue(tenantId, out var v) ? v : 0;
    }

    public async Task<long> GetTenantVersionAsync(string tenantId, CancellationToken cancellationToken)
    {
        var call = Interlocked.Increment(ref _versionCalls);
        OnVersionCall?.Invoke(call);
        if (HoldVersion is { } hold) await hold.Task;
        if (Unreachable) throw new HttpRequestException("connection refused");
        return Version(tenantId);
    }

    public Task<AuthorizationContextSnapshot> GetContextAsync(string subjectToken, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _contextCalls);
        if (Unreachable) throw new HttpRequestException("connection refused");
        if (RejectSubject) throw new SubjectRejectedException("refused");

        // Like the Auth service: the subject comes from the token itself.
        var jwt = new JsonWebToken(subjectToken);
        var tenantId = jwt.GetClaim("tenant_id").Value;
        var userId = Guid.Parse(jwt.Subject);
        lock (_gate)
        {
            var active = !_inactive.Contains(userId);
            var grants = !active ? new HashSet<string>()
                : _grants.TryGetValue((tenantId, userId), out var g) ? new HashSet<string>(g)
                : new HashSet<string>(DefaultGrants?.Invoke() ?? Array.Empty<string>());
            return Task.FromResult(new AuthorizationContextSnapshot(tenantId, userId, Version(tenantId), active, true, grants, Array.Empty<string>()));
        }
    }
}

/// <summary>A clock the test moves by hand (monotonic timestamps in ticks).</summary>
public sealed class ManualClock : TimeProvider
{
    private long _ticks;
    private readonly DateTimeOffset _start = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Read(ref _ticks);

    public override DateTimeOffset GetUtcNow() => _start + TimeSpan.FromTicks(Interlocked.Read(ref _ticks));

    public void Advance(TimeSpan by) => Interlocked.Add(ref _ticks, by.Ticks);
}

/// <summary>
/// The real API pipeline with Phase 2 enforcement configured, and the fake Auth service. Every request confirms the
/// version (V = 0 unless set), so tests can change grants between requests.
/// </summary>
public class PolicyApiFactory : SecuredApiFactory
{
    private readonly string? _connectionString;

    public PolicyApiFactory() : this(null) { }

    internal PolicyApiFactory(string? connectionString) : base("Testing", new[] { AllowedTenant })
    {
        _connectionString = connectionString;
        GrantEverythingByDefault = false;
    }

    protected override void ConfigureMore(IWebHostBuilder builder)
    {
        if (_connectionString != null) builder.UseSetting("ConnectionStrings:CorePlatformConnectionString", _connectionString);
    }
}

/// <summary>Builds the provider directly, for unit tests of the caches and the clock.</summary>
internal static class ProviderFactory
{
    public static AuthorizationContextProvider Create(FakeAuthorizationSource source, ManualClock clock, Action<PolicyEnforcementOptions>? configure = null)
    {
        var options = new PolicyEnforcementOptions { VersionCheckSeconds = 5 };
        configure?.Invoke(options);
        return new AuthorizationContextProvider(source, clock, new StaticOptionsMonitor(options),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthorizationContextProvider>.Instance);
    }

    private sealed class StaticOptionsMonitor : Microsoft.Extensions.Options.IOptionsMonitor<PolicyEnforcementOptions>
    {
        public StaticOptionsMonitor(PolicyEnforcementOptions value) => CurrentValue = value;
        public PolicyEnforcementOptions CurrentValue { get; }
        public PolicyEnforcementOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<PolicyEnforcementOptions, string?> listener) => null;
    }
}

/// <summary>Tokens for the pipeline tests.</summary>
internal static class PolicyTokens
{
    public static string For(Guid user, string tenant = SecuredApiFactory.AllowedTenant, IDictionary<string, object>? extraClaims = null) =>
        SecuredApiFactory.Token(tenantId: tenant, subject: user.ToString(), extraClaims: extraClaims);

    public static readonly ConcurrentDictionary<string, Guid> Users = new();

    public static Guid User(string name) => Users.GetOrAdd(name, _ => Guid.NewGuid());
}
