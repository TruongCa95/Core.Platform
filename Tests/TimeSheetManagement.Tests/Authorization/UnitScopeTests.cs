using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Behaviors;
using BuildingBlocks.Models;
using Domain.Entities.Organization;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace TimeSheetManagement.Tests.Authorization;

/// <summary>Unit scope (HR extension, Phase 1): what a scope includes, how it narrows, and how the pipeline applies it.</summary>
public class UnitScopeTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    [Fact]
    public void AllIncludesEverythingEvenARowWithoutAUnit()
    {
        Assert.True(UnitScope.All.Includes(A));
        Assert.True(UnitScope.All.Includes(null));
    }

    [Fact]
    public void AUnitScopeIncludesOnlyItsUnitsAndNeverARowWithoutOne()
    {
        var scope = UnitScope.Of(new[] { A });

        Assert.True(scope.Includes(A));
        Assert.False(scope.Includes(B));
        Assert.False(scope.Includes(null));
        Assert.False(UnitScope.None.Includes(A));
        Assert.True(UnitScope.Of(Array.Empty<Guid>()).IsNone);
    }

    [Fact]
    public void AFilterCanOnlyNarrowTheScopeNeverWidenIt()
    {
        var scope = UnitScope.Of(new[] { A });

        Assert.Equal(scope, scope.Narrow(null));
        Assert.True(scope.Narrow(B).IsNone);
        Assert.Equal(new[] { A }, scope.Narrow(A).Units);
        Assert.Equal(new[] { A }, scope.Intersect(UnitScope.Of(new[] { A, B })).Units);
        Assert.True(scope.Intersect(UnitScope.Of(new[] { B })).IsNone);
        Assert.Equal(scope, scope.Intersect(UnitScope.All));
        Assert.Equal(scope, UnitScope.All.Intersect(scope));
    }

    // ---- the pipeline

    private sealed record Scoped : IRequest<bool>, IUnitScopedRequest
    {
        public string ScopePermission => "CLASSROOM.VIEW";
        public UnitScope Scope { get; set; } = UnitScope.None;
    }

    private sealed record NotScoped : IRequest<bool>;

    private sealed class Permissions(UnitScope scope) : IPermissionService
    {
        public Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default) => Task.FromResult(!scope.IsNone);
        public Task EnsureAsync(string permission, string deniedMessage, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<(IReadOnlyList<string> Permissions, long Version)> GetEffectiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<string>, long)>((Array.Empty<string>(), 1));
        public Task<UnitScope> GetScopeAsync(string permission, CancellationToken cancellationToken = default) => Task.FromResult(scope);
    }

    private static async Task<bool> Run<T>(T request, UnitScope scope, bool openedThroughAUnitRole) where T : notnull
    {
        var http = new DefaultHttpContext();
        if (openedThroughAUnitRole) UnitScopeMarker.MarkUnitScopedOnly(http, "CLASSROOM.VIEW");
        var behavior = new UnitScopeBehavior<T, bool>(
            new Permissions(scope), new HttpContextAccessor { HttpContext = http }, NullLogger<UnitScopeBehavior<T, bool>>.Instance);
        return await behavior.Handle(request, _ => Task.FromResult(true), default);
    }

    [Fact]
    public async Task AScopedRequestGetsTheCallersScopeWhateverTheClientSent()
    {
        var request = new Scoped { Scope = UnitScope.All };

        await Run(request, UnitScope.Of(new[] { A }), openedThroughAUnitRole: true);

        Assert.Equal(new[] { A }, request.Scope.Units);
        Assert.False(request.Scope.IsAll);
    }

    [Fact]
    public async Task ARequestThatIgnoresUnitsIsRefusedWhenTheEndpointWasOpenedOnlyThroughAUnitRole()
    {
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => Run(new NotScoped(), UnitScope.Of(new[] { A }), openedThroughAUnitRole: true));
    }

    [Fact]
    public async Task ARequestThatIgnoresUnitsRunsForATenantWideCaller()
    {
        Assert.True(await Run(new NotScoped(), UnitScope.All, openedThroughAUnitRole: false));
    }
}

/// <summary>An assignment period is judged by whole days; an open end (null) never ends.</summary>
public class EmployeeAssignmentOverlapTests
{
    private static EmployeeAssignment Period(string from, string? to) => new()
    {
        EffectiveFrom = DateTime.Parse(from),
        EffectiveTo = to == null ? null : DateTime.Parse(to),
    };

    [Theory]
    [InlineData("2026-01-01", "2026-06-30", "2026-06-30", null, true)]   // share the last day
    [InlineData("2026-01-01", "2026-06-30", "2026-07-01", null, false)]  // the next day starts after
    [InlineData("2026-01-01", null, "2030-01-01", "2030-02-01", true)]   // an open period reaches far ahead
    [InlineData("2026-03-01", "2026-03-31", "2026-01-01", "2026-02-28", false)]
    [InlineData("2026-03-01", "2026-03-31", "2026-02-01", "2026-03-01", true)]
    public void OverlapIsBySharedDays(string from, string? to, string otherFrom, string? otherTo, bool expected)
    {
        Assert.Equal(expected, Period(from, to).Overlaps(DateTime.Parse(otherFrom), otherTo == null ? null : DateTime.Parse(otherTo)));
    }
}
