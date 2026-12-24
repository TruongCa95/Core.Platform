using System.Linq.Expressions;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore.Query;
using Modules.Payroll.Application.Commands.DeleteTaxContractType;
using Modules.Payroll.Application.Commands.DeleteTaxRule;
using Modules.Payroll.Application.Commands.DeleteTeacherTaxProfile;
using Modules.Payroll.Application.Commands.UpsertTaxContractType;
using Modules.Payroll.Application.Commands.UpsertTaxRule;
using Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile;
using Modules.Payroll.Application.Queries.GetListTeacherTaxProfile;
using Modules.Payroll.Application.Queries.GetTaxConfiguration;
using Modules.Payroll.Application.Queries.PreviewTax;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Contracts;
using Xunit;

namespace TimeSheetManagement.Tests.Payroll;

// Test doubles: lists that EF's async operators (ToListAsync, AnyAsync...) can run on.

internal sealed class PayrollUnitOfWork : IUnitOfWork
{
    public readonly ListRepository<TaxContractType> Types = new();
    public readonly ListRepository<TaxRule> Rules = new();
    public readonly ListRepository<TeacherTaxProfile> Profiles = new();
    public readonly ListRepository<TimesheetPeriod> Periods = new();
    private readonly Dictionary<Type, object> _others = new();

    /// <summary>The list behind any other repository, created on first use.</summary>
    public ListRepository<T> Repo<T>() where T : Domain.Entities.BaseEntity
    {
        if (!_others.TryGetValue(typeof(T), out var repo)) _others[typeof(T)] = repo = new ListRepository<T>();
        return (ListRepository<T>)repo;
    }

    public IRepository<TaxContractType> TaxContractTypes => Types;
    public IRepository<TaxRule> TaxRules => Rules;
    public IRepository<TeacherTaxProfile> TeacherTaxProfiles => Profiles;
    public IRepository<PayrollPayment> PayrollPayments => Repo<PayrollPayment>();
    public IRepository<RevenueEntry> RevenueEntries => Repo<RevenueEntry>();
    public IRepository<KpiChangeRequest> KpiChangeRequests => Repo<KpiChangeRequest>();
    public IRepository<PayrollAdjustment> PayrollAdjustments => Repo<PayrollAdjustment>();
    public IRepository<Domain.Entities.Organization.Position> Positions => Repo<Domain.Entities.Organization.Position>();
    public IRepository<Domain.Entities.Organization.Employee> Employees => Repo<Domain.Entities.Organization.Employee>();
    public IRepository<Domain.Entities.Organization.EmployeeAssignment> EmployeeAssignments => Repo<Domain.Entities.Organization.EmployeeAssignment>();
    public IRepository<Domain.Entities.WorkSchedule.WorkShift> WorkShifts => Repo<Domain.Entities.WorkSchedule.WorkShift>();
    public IRepository<Domain.Entities.WorkSchedule.WorkScheduleRule> WorkScheduleRules => Repo<Domain.Entities.WorkSchedule.WorkScheduleRule>();
    public IRepository<Domain.Entities.WorkSchedule.WorkScheduleEntry> WorkScheduleEntries => Repo<Domain.Entities.WorkSchedule.WorkScheduleEntry>();
    public IRepository<Domain.Entities.Audit.AuditEntry> AuditEntries => Repo<Domain.Entities.Audit.AuditEntry>();
    public IRepository<Domain.Entities.WorkSchedule.WorkConflictReview> WorkConflictReviews => Repo<Domain.Entities.WorkSchedule.WorkConflictReview>();
    public IRepository<Domain.Entities.Approval.ApprovalProcessSetting> ApprovalProcessSettings => Repo<Domain.Entities.Approval.ApprovalProcessSetting>();
    public IRepository<Domain.Entities.Approval.ApprovalDefinition> ApprovalDefinitions => Repo<Domain.Entities.Approval.ApprovalDefinition>();
    public IRepository<Domain.Entities.Approval.ApprovalDefinitionVersion> ApprovalDefinitionVersions => Repo<Domain.Entities.Approval.ApprovalDefinitionVersion>();
    public IRepository<Domain.Entities.Approval.ApprovalLevel> ApprovalLevels => Repo<Domain.Entities.Approval.ApprovalLevel>();
    public IRepository<Domain.Entities.Approval.ApprovalInstance> ApprovalInstances => Repo<Domain.Entities.Approval.ApprovalInstance>();
    public IRepository<Domain.Entities.Approval.ApprovalInstanceUnit> ApprovalInstanceUnits => Repo<Domain.Entities.Approval.ApprovalInstanceUnit>();
    public IRepository<Domain.Entities.Approval.ApprovalTask> ApprovalTasks => Repo<Domain.Entities.Approval.ApprovalTask>();
    public IRepository<Domain.Entities.Approval.ApprovalTaskCandidate> ApprovalTaskCandidates => Repo<Domain.Entities.Approval.ApprovalTaskCandidate>();
    public IRepository<Domain.Entities.Approval.ApprovalAction> ApprovalActions => Repo<Domain.Entities.Approval.ApprovalAction>();
    public IRepository<Domain.Entities.Approval.ApprovalShadowRun> ApprovalShadowRuns => Repo<Domain.Entities.Approval.ApprovalShadowRun>();
    public IRepository<TimeSheet> TimeSheets => Repo<TimeSheet>();
    public IRepository<ClassRoom> Classrooms => Repo<ClassRoom>();
    public IRepository<ClassRoomTimeSheet> ClassRoomTimeSheets => Repo<ClassRoomTimeSheet>();
    public IRepository<Students> Students => Repo<Students>();
    public IRepository<Salary> Salaries => Repo<Salary>();
    public IRepository<TimesheetReview> TimesheetReviews => Repo<TimesheetReview>();
    public IRepository<StudentClasses> StudentClasses => Repo<StudentClasses>();
    public IRepository<TeacherClassMonthlyKPI> TeacherClassMonthlyKPIs => Repo<TeacherClassMonthlyKPI>();
    public IRepository<KPICriteria> KPICriterias => Repo<KPICriteria>();
    public IRepository<KPIScale> KPIScales => Repo<KPIScale>();
    public IRepository<TimeSheetSchedule> TimeSheetSchedules => Repo<TimeSheetSchedule>();
    public IRepository<TimesheetPeriod> TimesheetPeriods => Periods;
    public IRepository<TimesheetSubmission> TimesheetSubmissions => Repo<TimesheetSubmission>();
    public IRepository<AppNotification> Notifications => Repo<AppNotification>();
    public IRepository<Announcement> Announcements => Repo<Announcement>();
    private readonly List<Func<Task>> _afterCommit = new();
    public int Completed { get; private set; }

    public async Task<int> CompleteAsync()
    {
        Completed++;
        var actions = _afterCommit.ToList();
        _afterCommit.Clear();
        foreach (var action in actions) await action();
        return 1;
    }

    public void AfterCommit(Func<Task> action) => _afterCommit.Add(action);
    public void Dispose() { }
}

internal sealed class ListRepository<T> : IRepository<T> where T : Domain.Entities.BaseEntity
{
    public readonly List<T> Items = new();
    // Like the real repository, GetAll() is not tracked: it hands out copies, so a change made to what it returns is
    // lost. GetListByCondition is tracked and hands out the stored entities.
    private static readonly System.Reflection.MethodInfo Clone =
        typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
    public IQueryable<T> GetAll() => new AsyncQueryable<T>(Items.Select(x => (T)Clone.Invoke(x, null)!).ToList());
    private IQueryable<T> Tracked() => new AsyncQueryable<T>(Items);
    public Task AddAsync(T entity) { Items.Add(entity); return Task.CompletedTask; }
    public Task<T> GetByIdAsync(Guid id) => Task.FromResult(Items.First(x => x.Id == id));
    public Task UpdateAsync(T entity) => Task.CompletedTask;
    public Task UpdateByIdsAsync(IEnumerable<T> entities) => Task.CompletedTask;
    public Task DeleteAsync(Guid id) { Items.RemoveAll(x => x.Id == id); return Task.CompletedTask; }
    public Task AddRangeAsync(IEnumerable<T> entities) { Items.AddRange(entities); return Task.CompletedTask; }
    public Task DeleteByIdsAsync(IEnumerable<Guid> ids) { Items.RemoveAll(x => ids.Contains(x.Id)); return Task.CompletedTask; }
    public IQueryable<T> GetListByIdAsync(IEnumerable<Guid> ids) => GetAll().Where(x => ids.Contains(x.Id));
    public IQueryable<T> GetListByCondition(Expression<Func<T, bool>> predicate) => Tracked().Where(predicate);
    public Task<List<T>> GetListByConditionAsync(Expression<Func<T, bool>> predicate) => Task.FromResult(Items.AsQueryable().Where(predicate).ToList());
    public Task<List<T>> GetFilteredAsync(Expression<Func<T, bool>> filter, int page, int pageSize) =>
        Task.FromResult(Items.AsQueryable().Where(filter).Skip((page - 1) * pageSize).Take(pageSize).ToList());
    public Task<T?> GetOne(Expression<Func<T, bool>> predicate) => Task.FromResult(Items.AsQueryable().FirstOrDefault(predicate));
}

internal sealed class AsyncQueryable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    public AsyncQueryable(IEnumerable<T> items) : base(items) { }
    public AsyncQueryable(Expression expression) : base(expression) { }
    IQueryProvider IQueryable.Provider => new AsyncProvider(this);

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) => new Enumerator(this.AsEnumerable().GetEnumerator());

    private sealed class Enumerator(IEnumerator<T> inner) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;
        public ValueTask<bool> MoveNextAsync() => new(inner.MoveNext());
        public ValueTask DisposeAsync() { inner.Dispose(); return default; }
    }

    private sealed class AsyncProvider(IQueryProvider inner) : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression) => new AsyncQueryable<T>(expression);
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new AsyncQueryable<TElement>(expression);
        public object? Execute(Expression expression) => inner.Execute(expression);
        public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var resultType = typeof(TResult).GetGenericArguments()[0];
            var value = typeof(IQueryProvider).GetMethods()
                .Single(m => m.Name == nameof(IQueryProvider.Execute) && m.IsGenericMethod)
                .MakeGenericMethod(resultType).Invoke(inner, new object[] { expression });
            return (TResult)typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(resultType).Invoke(null, new[] { value })!;
        }
    }
}
