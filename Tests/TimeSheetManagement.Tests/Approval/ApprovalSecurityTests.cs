using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Modules.Approval.Api;
using TimeSheetManagement.Tests.Authorization;
using TimeSheetManagement.Tests.Security;
using Xunit;

namespace TimeSheetManagement.Tests.Approval;

/// <summary>Approval endpoints through the real pipeline: module access AND the action permission, and nothing opens without a permission.</summary>
[Collection(PhaseSCollection.Name)]
public sealed class ApprovalSecurityTests : IClassFixture<PolicyApiFactory>
{
    private const string Tenant = SecuredApiFactory.AllowedTenant;
    private readonly PolicyApiFactory _factory;

    public ApprovalSecurityTests(PolicyApiFactory factory)
    {
        _factory = factory;
        _factory.Source.Reset();
    }

    private async Task<HttpStatusCode> SendAsync(HttpMethod method, string path, Guid user)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PolicyTokens.For(user));
        if (method != HttpMethod.Get) request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        return (await _factory.CreateClient().SendAsync(request)).StatusCode;
    }

    [Theory]
    [InlineData("GET", "/api/Approval/Definitions")]
    [InlineData("GET", "/api/Approval/Settings")]
    [InlineData("PUT", "/api/Approval/Settings")]
    [InlineData("GET", "/api/Approval/Tasks/Mine")]
    [InlineData("GET", "/api/Approval/Monitor")]
    [InlineData("GET", "/api/Approval/Roles")]
    [InlineData("POST", "/api/Approval/Tasks/00000000-0000-0000-0000-000000000001/Approve")]
    [InlineData("POST", "/api/Approval/Tasks/00000000-0000-0000-0000-000000000001/Assign")]
    [InlineData("POST", "/api/Approval/Instances/00000000-0000-0000-0000-000000000001/Cancel")]
    public async Task WithoutAnyPermissionEveryApprovalEndpointIsForbidden(string method, string path)
    {
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(new HttpMethod(method), path, Guid.NewGuid()));
    }

    [Fact]
    public async Task TheActionAloneWithoutModuleAccessIsForbiddenAndAnotherModuleOpensNothing()
    {
        var actionOnly = Guid.NewGuid();
        var otherModule = Guid.NewGuid();
        _factory.Source.Grant(Tenant, actionOnly, "APPROVAL.TASK_MANAGE");
        _factory.Source.Grant(Tenant, otherModule, "TIMESHEET.ACCESS", "TIMESHEET.VIEW");
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(HttpMethod.Get, "/api/Approval/Instances/00000000-0000-0000-0000-000000000001/EligibleAssignees", actionOnly));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(HttpMethod.Get, "/api/Approval/Tasks/Mine", otherModule));
    }

    [Fact]
    public async Task ViewingDefinitionsDoesNotAllowPublishingOrEnabling()
    {
        var viewer = Guid.NewGuid();
        _factory.Source.Grant(Tenant, viewer, "APPROVAL.ACCESS", "APPROVAL.DEFINITION_VIEW");
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(HttpMethod.Post, "/api/Approval/Definitions", viewer));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(HttpMethod.Post, "/api/Approval/Definitions/00000000-0000-0000-0000-000000000001/Versions/00000000-0000-0000-0000-000000000002/Publish", viewer));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(HttpMethod.Put, "/api/Approval/Settings", viewer));
    }

    [Fact]
    public void EveryApprovalActionHasExactlyOnePermissionAndNoneIsAnonymous()
    {
        var actions = typeof(ApprovalDefinitionsController).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)).Where(m => m.GetCustomAttributes().Any(a => a is HttpMethodAttribute)).ToList();
        Assert.NotEmpty(actions);
        Assert.All(actions, m => Assert.Single(m.GetCustomAttributes<HasPermissionAttribute>()));
    }
}
