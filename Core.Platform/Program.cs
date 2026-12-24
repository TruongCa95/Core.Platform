using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using BuildingBlocks.Security;
using Core.Platform;
using Core.Platform.Middleware;
using Infrastructure;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Modules.Classroom.Infrastructure;
using Modules.Notification.Infrastructure;
using Modules.Payroll.Infrastructure;
using Modules.Student.Infrastructure;
using Modules.Timesheet.Infrastructure;
using Modules.Organization.Infrastructure;
using Modules.Approval.Infrastructure;
using Modules.Audit.Infrastructure;
using Modules.WorkSchedule.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Only the configured frontend origins may call the API from a browser (credentials are allowed, so never "*").
const string FrontendCorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<ICommandRunner, Command>();
builder.Services.AddScoped<IQueryRunner, QueryRunner>();
builder.Services.AddMediatRServices();

// Multi-Tenant Context
builder.Services.AddScoped<ITenantContext, TenantContext>();

// Interim tenant restriction (Phase S, until Phase 4 isolates business data per tenant): the allow-list must be
// configured in every environment, Development included, or the API does not start. Business data is not
// tenant-isolated yet, so serving an unlisted tenant would expose (and let it change) another tenant's data.
var tenantAccess = builder.Configuration.GetSection(InterimTenantAccessOptions.SectionName).Get<InterimTenantAccessOptions>()
                   ?? new InterimTenantAccessOptions();
// A blank entry never allows anybody, so it does not count as configured.
tenantAccess.InterimAllowedTenantIds = tenantAccess.InterimAllowedTenantIds.Where(t => !string.IsNullOrWhiteSpace(t)).ToArray();
if (tenantAccess.InterimAllowedTenantIds.Length == 0)
{
    throw new InvalidOperationException(
        "Security:InterimAllowedTenantIds must list the tenant ids allowed on the business API (the tenant that owns " +
        "the business data). Locally: dotnet user-secrets set \"Security:InterimAllowedTenantIds:0\" \"<tenant id>\" --project Core.Platform");
}
builder.Services.Configure<InterimTenantAccessOptions>(o => o.InterimAllowedTenantIds = tenantAccess.InterimAllowedTenantIds);

// Authorization: every endpoint needs an authenticated caller from an allowed tenant. The same policy is the
// default ([Authorize]) and the fallback (endpoints without any attribute), so nothing is anonymous by accident;
// only an explicit [AllowAnonymous] opts out.
var baselinePolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
    .RequireAuthenticatedUser()
    .AddRequirements(new TenantAccessRequirement())
    .Build();
builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = baselinePolicy;
    options.FallbackPolicy = baselinePolicy;
});

builder.Services.AddScoped<IAuthorizationHandler, TenantAccessHandler>();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var authority = jwtSettings.GetValue<string>("Authority") ?? "http://localhost:8080";

// Phase 2: module access and action permissions from the Auth service's versioned context ("Authorization" section).
// Always enforced: the permission matrix decides. Role and permission
// claims in the token are never used for a decision. Startup fails if the configuration would not fail closed.
builder.Services.AddPolicyEnforcement(builder.Configuration, authority);
var validIssuer = jwtSettings.GetValue<string>("ValidIssuer") ?? "https://auth.company.com";
var audience = jwtSettings.GetValue<string>("Audience") ?? "core-platform-api";
var requireHttps = jwtSettings.GetValue<bool>("RequireHttpsMetadata", false);
// Key ids of signing keys that were exposed. Tokens naming them are rejected even if the key is still served.
var compromisedKeyIds = new HashSet<string>(
    jwtSettings.GetSection("CompromisedKeyIds").Get<string[]>() ?? Array.Empty<string>(), StringComparer.Ordinal);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = requireHttps;
        // Phase 1: keep the token's claim names (sub, role, tenant_id, preferred_username) as they are.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = validIssuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 },
            ClockSkew = TimeSpan.FromSeconds(30),
            // Access tokens only (RFC 9068 header typ=at+jwt); ID tokens or other JWTs are refused.
            ValidTypes = new[] { "at+jwt" },
            NameClaimType = "preferred_username",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var kid = (context.SecurityToken as JsonWebToken)?.Kid;
                if (string.IsNullOrEmpty(kid) || compromisedKeyIds.Contains(kid))
                {
                    context.Fail("The token's signing key is not trusted.");
                    return Task.CompletedTask;
                }
                // A user token: the subject is the stable user id (never a username), and it is not a service token.
                var principal = context.Principal;
                if (!Guid.TryParse(principal?.FindFirst("sub")?.Value, out _))
                {
                    context.Fail("The token's subject is not a user id.");
                }
                else if (principal!.HasClaim(c => c.Type == "client_id"))
                {
                    context.Fail("Service tokens are not accepted here.");
                }
                else if ((context.SecurityToken as JsonWebToken)?.Audiences.Count() != 1)
                {
                    // One audience per token (D5): a token also valid for another API is not accepted.
                    context.Fail("The token must have exactly one audience.");
                }
                return Task.CompletedTask;
            }
        };
    });

// Register Modules
builder.Services.AddStudentModule()
                .AddClassroomModule()
                .AddTimesheetModule()
                .AddPayrollModule()
                .AddNotificationModule()
                .AddOrganizationModule()
                .AddWorkScheduleModule()
                .AddAuditModule()
                .AddApprovalModule();

var connectionString = builder.Configuration.GetConnectionString("CorePlatformConnectionString");
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// Global error handling
app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseCors(FrontendCorsPolicy);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposes the entry point to WebApplicationFactory in the security tests.
public partial class Program { }
