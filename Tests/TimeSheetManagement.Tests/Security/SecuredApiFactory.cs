using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Authorization.Enforcement;
using TimeSheetManagement.Tests.Authorization;

namespace TimeSheetManagement.Tests.Security;

/// <summary>
/// Runs the real API pipeline (middleware, authentication, authorization) with a throwaway signing key instead of
/// the auth service's JWKS, and a database address that cannot be reached, so no test touches real data.
/// </summary>
public class SecuredApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://auth.company.com";
    public const string Audience = "core-platform-api";
    public const string CurrentKid = "test-current-kid";
    public const string CompromisedKid = "test-compromised-kid";
    public const string AllowedTenant = "tenant-a";
    public const string OtherTenant = "tenant-b";
    public const string FrontendOrigin = "http://localhost:3000";
    /// <summary>The default subject: a user id, as the auth service issues (Phase 1).</summary>
    public const string TeacherAId = "6f1c2a0e-4b7d-4c3e-9a51-0d2b7e9c1a11";

    private static readonly RSA SigningKey = RSA.Create(2048);

    private readonly string _environment;
    private readonly string[] _allowedTenants;

    public SecuredApiFactory() : this("Testing", new[] { AllowedTenant }) { }

    protected internal SecuredApiFactory(string environment, string[] allowedTenants)
    {
        _environment = environment;
        _allowedTenants = allowedTenants;
    }

    /// <summary>
    /// The fake Auth service. Permissions are always enforced, so by default it grants every catalog permission and the
    /// tests here check the layers underneath (token validation, tenant allow-list, fallback policy).
    /// </summary>
    public FakeAuthorizationSource Source { get; } = new();

    /// <summary>False for the Phase 2 tests: a user holds only what the test grants.</summary>
    protected bool GrantEverythingByDefault { get; set; } = true;

    /// <summary>Everything the application logged, to check that tokens never end up in logs.</summary>
    public ConcurrentQueue<string> LogMessages { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        // Unreachable on purpose: requests that pass authorization fail at the database, never reach real data.
        builder.UseSetting("ConnectionStrings:CorePlatformConnectionString",
            "server=127.0.0.1;port=1;database=none;user=none;password=none;Connection Timeout=1");
        // The legacy API-key gate stays off, so every 401 asserted here comes from JWT validation.
        builder.UseSetting("JwtSettings:CompromisedKeyIds:0", CompromisedKid);
        builder.UseSetting("Cors:AllowedOrigins:0", FrontendOrigin);
        // The service client of the (fake) Auth service; every request confirms the policy version (V = 0).
        builder.UseSetting("Authorization:ClientId", "core-platform");
        builder.UseSetting("Authorization:ClientSecret", "test-only-secret");
        builder.UseSetting("Authorization:ServiceBaseUrl", "http://127.0.0.1:1");
        builder.UseSetting("Authorization:VersionCheckSeconds", "0");
        for (var i = 0; i < _allowedTenants.Length; i++)
        {
            builder.UseSetting($"Security:InterimAllowedTenantIds:{i}", _allowedTenants[i]);
        }
        // An empty list stays empty even on a machine whose user-secrets (Development) name a tenant: a blank first
        // entry overrides it, and blank entries do not count.
        if (_allowedTenants.Length == 0) builder.UseSetting("Security:InterimAllowedTenantIds:0", "");

        builder.ConfigureLogging(logging => logging.AddProvider(new CapturingLoggerProvider(LogMessages)));

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IAuthorizationContextSource>(sp =>
            {
                if (GrantEverythingByDefault)
                {
                    var catalog = sp.GetRequiredService<AuthorizationCatalog>();
                    Source.DefaultGrants = () => catalog.Permissions.Select(p => p.Code);
                }
                return Source;
            });
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                // The same RSA key published under the current and under a compromised key id: a token naming the
                // compromised id has a valid signature, so only the key-id denylist can reject it.
                configuration.SigningKeys.Add(new RsaSecurityKey(SigningKey) { KeyId = CurrentKid });
                configuration.SigningKeys.Add(new RsaSecurityKey(SigningKey) { KeyId = CompromisedKid });
                options.Configuration = configuration;
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });
        });

        ConfigureMore(builder);
    }

    /// <summary>Further settings and services for derived factories (applied last, so they win).</summary>
    protected virtual void ConfigureMore(IWebHostBuilder builder)
    {
    }

    public static string Token(
        string? tenantId = AllowedTenant,
        string subject = TeacherAId,
        string issuer = Issuer,
        string audience = Audience,
        string kid = CurrentKid,
        string algorithm = SecurityAlgorithms.RsaSha256,
        RSA? key = null,
        DateTime? expires = null,
        DateTime? notBefore = null,
        IDictionary<string, object>? extraClaims = null,
        string? tokenType = "at+jwt",
        string[]? audiences = null)
    {
        var now = DateTime.UtcNow;
        var claims = new Dictionary<string, object> { ["sub"] = subject, ["preferred_username"] = "teacher-a" };
        if (audiences != null) claims["aud"] = audiences;
        if (tenantId != null) claims["tenant_id"] = tenantId;
        if (extraClaims != null)
        {
            foreach (var (name, value) in extraClaims) claims[name] = value;
        }

        var exp = expires ?? now.AddMinutes(5);
        var nbf = notBefore ?? (exp < now ? exp.AddMinutes(-10) : now.AddSeconds(-5));
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audiences == null ? audience : null,
            TokenType = tokenType,
            Claims = claims,
            IssuedAt = nbf,
            NotBefore = nbf,
            Expires = exp,
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(key ?? SigningKey) { KeyId = kid }, algorithm)
        };
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(descriptor);
    }

    public static string Hs256Token()
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            TokenType = "at+jwt",
            Claims = new Dictionary<string, object> { ["sub"] = TeacherAId, ["tenant_id"] = AllowedTenant },
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(SigningKey.ExportSubjectPublicKeyInfo()) { KeyId = CurrentKid },
                SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    public static string UnsignedToken()
    {
        static string B64(string json) => Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(json));
        var exp = DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();
        return B64($"{{\"alg\":\"none\",\"typ\":\"at+jwt\",\"kid\":\"{CurrentKid}\"}}") + "." +
               B64($"{{\"iss\":\"{Issuer}\",\"aud\":\"{Audience}\",\"sub\":\"{TeacherAId}\",\"tenant_id\":\"{AllowedTenant}\",\"exp\":{exp}}}") + ".";
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages;
        public CapturingLoggerProvider(ConcurrentQueue<string> messages) => _messages = messages;
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(_messages);
        public void Dispose() { }

        private sealed class CapturingLogger : ILogger
        {
            private readonly ConcurrentQueue<string> _messages;
            public CapturingLogger(ConcurrentQueue<string> messages) => _messages = messages;
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
                => _messages.Enqueue(formatter(state, exception) + " " + exception);
        }
    }
}
