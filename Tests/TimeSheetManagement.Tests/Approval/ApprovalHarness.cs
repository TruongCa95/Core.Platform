using BuildingBlocks.Audit;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Approval.Application.Commands.CreateApprovalDefinition;
using Modules.Approval.Application.Commands.PublishApprovalVersion;
using Modules.Approval.Application.Commands.SaveApprovalDraft;
using Modules.Approval.Application.Commands.SetApprovalProcessMode;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;
using Modules.Approval.Contracts;
using Modules.Approval.Infrastructure;

namespace TimeSheetManagement.Tests.Approval;

/// <summary>
/// The approval engine on the real unit of work over EF in memory, with a fake user directory, permission service and
/// notification/audit sinks and one test process. Every <see cref="Scope"/> is a fresh request with a fresh context.
/// </summary>
public sealed class ApprovalHarness
{
    public const string TenantId = "tenant-a";
    public const string Process = "TEST_PROCESS";

    public static readonly Guid Submitter = Guid.NewGuid();
    public static readonly Guid Subject = Guid.NewGuid();
    public static readonly Guid Bob = Guid.NewGuid();
    public static readonly Guid Carol = Guid.NewGuid();
    public static readonly Guid Dave = Guid.NewGuid();
    public static readonly Guid Admin = Guid.NewGuid();
    public static readonly Guid Manager = Guid.NewGuid();
    public static readonly Guid Center = Guid.NewGuid();
    public static readonly Guid Room = Guid.NewGuid();
    public static readonly Guid OtherCenter = Guid.NewGuid();

    private readonly DbContextOptions<MySqlDBContext> _options = new DbContextOptionsBuilder<MySqlDBContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
    private readonly ServiceProvider _root;

    public ApprovalHarness()
    {
        Directory = new FakeDirectory();
        foreach (var (id, name) in new[] { (Submitter, "submitter"), (Subject, "subject"), (Bob, "bob"), (Carol, "carol"), (Dave, "dave"), (Admin, "admin"), (Manager, "manager") })
            Directory.Users[id] = new DirectoryUser(id, name, name + "@x", name.ToUpperInvariant());
        Directory.Units = new[]
        {
            new DirectoryOrgUnit(Center, "C", "Center", true, null, "", true), new DirectoryOrgUnit(Room, "R", "Room", true, Center, "", true),
            new DirectoryOrgUnit(OtherCenter, "O", "Other", true, null, "", true)
        };
        Adapter = new TestAdapter(this);

        var services = new ServiceCollection();
        services.AddSingleton<ITenantContext>(new TenantStub());
        services.AddSingleton<IUserDirectory>(Directory);
        services.AddSingleton<IPermissionService>(Permissions);
        services.AddSingleton<ICurrentUserService>(Current);
        services.AddSingleton<INotificationService>(Notices);
        services.AddSingleton<IAuditTrail>(Audit);
        services.AddSingleton<IApprovalProcess>(new TestProcess());
        services.AddSingleton<IApprovalBusinessAdapter>(Adapter);
        services.AddScoped<IUnitOfWork>(_ => NewUnitOfWork());
        services.AddApprovalModule();
        Permissions.Granted.Add(ApprovalAuthorizationCatalog.TaskAct);
        Permissions.Granted.Add(ApprovalAuthorizationCatalog.TaskManage);
        _root = services.BuildServiceProvider();
        Current.UserId = Manager;
    }

    public FakeDirectory Directory { get; }

    public TestAdapter Adapter { get; }

    public FakePermissions Permissions { get; } = new();

    public FakeCurrentUser Current { get; } = new();

    public NoticeSink Notices { get; } = new();

    public AuditSink Audit { get; } = new();

    /// <summary>Units the next submitted request involves.</summary>
    public List<Guid> InvolvedUnits { get; } = new() { Center };

    public string BusinessKey { get; set; } = "B1";

    public string Revision { get; set; } = "rev-1";

    public bool RefuseCompletion { get; set; }

    public int ApprovedCalls => Adapter.Approved.Count;

    private UnitOfWork NewUnitOfWork()
    {
        var context = new MySqlDBContext(_options, new TenantStub());
        return new UnitOfWork(context, new Repository<TimeSheet>(context), new Repository<ClassRoom>(context), new Repository<ClassRoomTimeSheet>(context),
            new Repository<Students>(context), new Repository<Salary>(context), new Repository<TimesheetReview>(context), new Repository<StudentClasses>(context));
    }

    public RequestScope Scope() => new(_root.CreateScope());

    public sealed class RequestScope : IDisposable
    {
        private readonly IServiceScope _scope;

        public RequestScope(IServiceScope scope) => _scope = scope;

        public T Get<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

        public T Create<T>() where T : class => ActivatorUtilities.CreateInstance<T>(_scope.ServiceProvider);

        public IUnitOfWork UnitOfWork => Get<IUnitOfWork>();

        public IApprovalRuntime Runtime => Get<IApprovalRuntime>();

        public IApprovalRequests Requests => Get<IApprovalRequests>();

        public void Dispose() => _scope.Dispose();
    }

    // ---- setup helpers -------------------------------------------------------------------------------------

    /// <summary>Creates, fills and publishes a definition for the test process with the given levels; returns the published version id.</summary>
    public async Task<(Guid DefinitionId, Guid VersionId)> PublishAsync(IReadOnlyList<ApprovalLevelDto> levels, Guid? orgUnitId = null, bool allowSelfSubmit = true,
        bool allowOnBehalf = true, string name = "Flow")
    {
        ApprovalDraftResult draft;
        using (var s = Scope())
        {
            draft = await s.Create<CreateApprovalDefinitionCommandHandler>().Handle(new CreateApprovalDefinitionCommand { ProcessType = Process, OrgUnitId = orgUnitId, Name = name }, default);
        }
        using (var s = Scope())
        {
            draft = await s.Create<SaveApprovalDraftCommandHandler>().Handle(new SaveApprovalDraftCommand
            {
                DefinitionId = draft.DefinitionId, VersionId = draft.VersionId, ExpectedVersion = draft.VersionToken, AllowSelfSubmit = allowSelfSubmit,
                AllowOnBehalf = allowOnBehalf, OnBehalfReasonCodes = new List<string> { "ABSENT" }, OnBehalfRequiresNote = false, Levels = levels.ToList()
            }, default);
        }
        using (var s = Scope())
        {
            draft = await s.Create<PublishApprovalVersionCommandHandler>().Handle(new PublishApprovalVersionCommand
            {
                DefinitionId = draft.DefinitionId, VersionId = draft.VersionId, ExpectedVersion = draft.VersionToken, AcknowledgeWarnings = true
            }, default);
        }
        return (draft.DefinitionId, draft.VersionId);
    }

    public async Task SetModeAsync(ApprovalMode mode, Guid? orgUnitId = null)
    {
        using var s = Scope();
        await s.Create<SetApprovalProcessModeCommandHandler>().Handle(new SetApprovalProcessModeCommand
            { ProcessType = Process, OrgUnitId = orgUnitId, Mode = mode, EnabledFromYear = mode == ApprovalMode.Enforce ? 2026 : null, EnabledFromMonth = mode == ApprovalMode.Enforce ? 1 : null }, default);
    }

    public static ApprovalLevelDto SpecificLevel(string label, params Guid[] users) => new()
    {
        Label = label, AssignmentMode = ApprovalAssignmentMode.SpecificUser, UserIds = users.ToList(), ScopePolicy = ApprovalScopePolicy.RequestUnit
    };

    public static ApprovalLevelDto RoleLevel(string label, string role, ApprovalSelectionPolicy selection = ApprovalSelectionPolicy.AssignedSingle, ApprovalScopePolicy scope = ApprovalScopePolicy.RequestUnit,
        ApprovalTieBreak tie = ApprovalTieBreak.None, int poolCap = 10) => new()
    {
        Label = label, AssignmentMode = ApprovalAssignmentMode.ScopedRole, RoleCodes = new List<string> { role }, ScopePolicy = scope, SelectionPolicy = selection, TieBreak = tie, PoolCap = poolCap
    };

    public static ApprovalLevelDto ResolverLevel(string label, ApprovalSelectionPolicy selection = ApprovalSelectionPolicy.CandidatePoolAnyOne) => new()
    {
        Label = label, AssignmentMode = ApprovalAssignmentMode.OrganizationalResolver, ResolverCode = NearestUnitHoldersResolver.ResolverCode, ScopePolicy = ApprovalScopePolicy.RequestUnit,
        SelectionPolicy = selection
    };

    public ApprovalSubmitContext Submit(Guid? actor = null, Guid? subject = null, bool onBehalf = false) =>
        new(Process, actor ?? Submitter, subject ?? Subject, 2026, 12, onBehalf, onBehalf ? "ABSENT" : null, null, BusinessKey);

    /// <summary>Starts a request and saves it (what a business handler does around the engine).</summary>
    public async Task<ApprovalStartResult> StartAsync(Guid? actor = null, Guid? subject = null, string key = "start-1", bool onBehalf = false)
    {
        using var s = Scope();
        var result = await s.Requests.StartAsync(Submit(actor, subject, onBehalf), key);
        await s.UnitOfWork.CompleteAsync();
        return result;
    }

    /// <summary>Acts as <paramref name="userId"/> and approves; saves; rethrows a refuse-after-save.</summary>
    public async Task<ApprovalActionResult> ApproveAsync(Guid taskId, Guid userId, string key = "k1")
    {
        Current.UserId = userId;
        using var s = Scope();
        var task = await s.UnitOfWork.ApprovalTasks.GetAll().FirstAsync(t => t.Id == taskId);
        var run = await s.Runtime.ApproveAsync(taskId, task.Version, key);
        await s.UnitOfWork.CompleteAsync();
        if (run.RefuseAfterSave != null) throw run.RefuseAfterSave;
        return run.Result;
    }

    public async Task<ApprovalActionResult> RejectAsync(Guid taskId, Guid userId, string reason = "no", string key = "k1")
    {
        Current.UserId = userId;
        using var s = Scope();
        var task = await s.UnitOfWork.ApprovalTasks.GetAll().FirstAsync(t => t.Id == taskId);
        var run = await s.Runtime.RejectAsync(taskId, task.Version, key, reason);
        await s.UnitOfWork.CompleteAsync();
        if (run.RefuseAfterSave != null) throw run.RefuseAfterSave;
        return run.Result;
    }

    public async Task<Domain.Entities.Approval.ApprovalTask> OpenTaskAsync(Guid instanceId)
    {
        using var s = Scope();
        return await s.UnitOfWork.ApprovalTasks.GetAll().Where(t => t.InstanceId == instanceId && (t.Status == ApprovalTaskStatus.Pending || t.Status == ApprovalTaskStatus.NeedsAssignment))
            .OrderBy(t => t.LevelOrder).FirstAsync();
    }

    public async Task<Domain.Entities.Approval.ApprovalInstance> InstanceAsync(Guid instanceId)
    {
        using var s = Scope();
        return await s.UnitOfWork.ApprovalInstances.GetAll().FirstAsync(i => i.Id == instanceId);
    }

    public async Task<List<Guid>> CandidatesAsync(Guid taskId, bool currentOnly = true)
    {
        using var s = Scope();
        return await s.UnitOfWork.ApprovalTaskCandidates.GetAll().Where(c => c.TaskId == taskId && (!currentOnly || c.IsCurrent)).Select(c => c.UserId).ToListAsync();
    }

    // ---- fakes -------------------------------------------------------------------------------------------

    private sealed class TenantStub : ITenantContext
    {
        public string? TenantId { get; set; } = ApprovalHarness.TenantId;
    }

    private sealed class TestProcess : IApprovalProcess
    {
        public string ProcessType => Process;

        public string DisplayName => "Test";

        public IReadOnlyCollection<ApprovalScopePolicy> AllowedScopePolicies { get; } = new[] { ApprovalScopePolicy.RequestUnit, ApprovalScopePolicy.SpecificUnit, ApprovalScopePolicy.Tenant };

        public bool AllowUnitOverride => true;

        public bool AllowOnBehalf => true;

        public IReadOnlyCollection<string> OnBehalfReasonCodes { get; } = new[] { "ABSENT" };
    }

    public sealed class TestAdapter : IApprovalBusinessAdapter
    {
        private readonly ApprovalHarness _h;

        public TestAdapter(ApprovalHarness harness) => _h = harness;

        public List<ApprovalOutcome> Approved { get; } = new();

        public List<ApprovalOutcome> Rejected { get; } = new();

        public string ProcessType => Process;

        public Task<ApprovalSubject> ValidateSubmissionAsync(ApprovalSubmitContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ApprovalSubject(_h.BusinessKey, context.SubjectUserId, null, "Subject", context.Year, context.Month,
                _h.InvolvedUnits.Select(u => new ApprovalUnitRef(u, ApprovalUnitSource.Sessions)).ToList()));

        public Task<ApprovalSnapshot> BuildSafeSnapshotAsync(ApprovalSubject subject, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ApprovalSnapshot("Title", new Dictionary<string, int> { ["sessions"] = 3 }, _h.Revision));

        public Task<bool> AuthorizeViewAsync(ApprovalSubject subject, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<ApprovalApplyCheck> ValidateBeforeCompletionAsync(ApprovalSubject subject, string revision, CancellationToken cancellationToken = default) =>
            Task.FromResult(_h.RefuseCompletion ? ApprovalApplyCheck.Refused("closed") : ApprovalApplyCheck.Ok);

        public Task HandleApprovedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default)
        {
            Approved.Add(outcome);
            return Task.CompletedTask;
        }

        public Task HandleRejectedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default)
        {
            Rejected.Add(outcome);
            return Task.CompletedTask;
        }

        public Task HandleChangesRequestedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default) => HandleRejectedAsync(outcome, cancellationToken);

        public ApprovalBusinessLink GetSafeBusinessLink(ApprovalSubject subject) => new("/test", "key=" + subject.BusinessKey);
    }

    public sealed class FakeDirectory : IUserDirectory
    {
        public Dictionary<Guid, DirectoryUser> Users { get; } = new();

        public IReadOnlyList<DirectoryOrgUnit> Units { get; set; } = Array.Empty<DirectoryOrgUnit>();

        /// <summary>Effective TASK_ACT holders per unit (null: tenant-wide). A unit query also returns the tenant-wide ones.</summary>
        public Dictionary<Guid, List<Guid>> ActHolders { get; } = new();

        public List<Guid> TenantActHolders { get; } = new();

        public List<Guid> ManageHolders { get; } = new();

        public List<Guid> Administrators { get; } = new() { Admin };

        public Dictionary<(string Role, Guid? Unit), List<Guid>> RoleHolders { get; } = new();

        public List<string> Roles { get; } = new() { "APPROVER" };

        public int RoleInUnitCalls { get; private set; }

        public bool RoleInUnitUnavailable { get; set; }

        public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Users.GetValueOrDefault(id));

        public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DirectoryUser>>(Users.Values.ToList());

        public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryUser>>(ids.Where(Users.ContainsKey).Select(i => Users[i]).ToList());

        public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryRole>>(Roles.Select(r => new DirectoryRole(r, r)).ToList());

        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) =>
            GetByPermissionAsync(tenantId, permission, includeAdministrators, null, cancellationToken);

        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, Guid? orgUnitId, CancellationToken cancellationToken = default)
        {
            var ids = new List<Guid>();
            if (permission == ApprovalAuthorizationCatalog.TaskManage) ids.AddRange(ManageHolders);
            else
            {
                ids.AddRange(TenantActHolders);
                var current = orgUnitId;
                var seen = new HashSet<Guid>();
                while (current is { } unit && seen.Add(unit))
                {
                    if (ActHolders.TryGetValue(unit, out var inUnit)) ids.AddRange(inUnit);   // held in the unit or through an ancestor
                    current = Units.FirstOrDefault(u => u.Id == unit)?.ParentId;
                }
            }
            if (includeAdministrators) ids.AddRange(Administrators);
            return Task.FromResult<IReadOnlyList<DirectoryUser>>(ids.Distinct().Where(Users.ContainsKey).Select(i => Users[i]).ToList());
        }

        public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryUser>>(roleCodes.SelectMany(r => RoleHolders.GetValueOrDefault((r, null)) ?? new List<Guid>()).Distinct().Select(i => Users[i]).ToList());

        public Task<IReadOnlyList<DirectoryUser>> GetByRolesInUnitAsync(string tenantId, IReadOnlyCollection<string> roleCodes, Guid orgUnitId, CancellationToken cancellationToken = default)
        {
            RoleInUnitCalls++;
            if (RoleInUnitUnavailable) throw new UserDirectoryUnavailableException("down");
            return Task.FromResult<IReadOnlyList<DirectoryUser>>(roleCodes.SelectMany(r => RoleHolders.GetValueOrDefault((r, orgUnitId)) ?? new List<Guid>()).Distinct().Select(i => Users[i]).ToList());
        }

        public Task<IReadOnlyList<DirectoryOrgUnit>> GetOrgUnitsAsync(string tenantId, CancellationToken cancellationToken = default) => Task.FromResult(Units);
    }

    public sealed class FakePermissions : IPermissionService
    {
        public HashSet<string> Granted { get; } = new();

        public Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default) => Task.FromResult(Granted.Contains(permission));

        public Task EnsureAsync(string permission, string deniedMessage, CancellationToken cancellationToken = default) =>
            Granted.Contains(permission) ? Task.CompletedTask : throw new OperationNotAllowedException(deniedMessage);

        public Task<(IReadOnlyList<string> Permissions, long Version)> GetEffectiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<string>, long)>((Granted.ToList(), 1));
    }

    public sealed class FakeCurrentUser : ICurrentUserService
    {
        public Guid UserId { get; set; }

        public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(new CurrentUser(UserId, "user", TenantId, "u@x"));
    }

    public sealed class NoticeSink : INotificationService
    {
        public List<(Guid[] Recipients, NotificationMessage Message)> Sent { get; } = new();

        public Task NotifyAsync(IEnumerable<DirectoryUser> recipients, NotificationMessage message, CancellationToken cancellationToken = default)
        {
            Sent.Add((recipients.Select(r => r.Id).ToArray(), message));
            return Task.CompletedTask;
        }

        public IEnumerable<Guid> AllRecipients => Sent.SelectMany(s => s.Recipients);
    }

    public sealed class AuditSink : IAuditTrail
    {
        public List<AuditRecord> Records { get; } = new();

        public Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }
    }
}
