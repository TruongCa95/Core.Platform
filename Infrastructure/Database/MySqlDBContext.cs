using BuildingBlocks.Models;
using Domain.Entities.Organization;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Entities.Approval;
using Domain.Entities.Audit;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database
{
    public class MySqlDBContext : DbContext
    {
        private readonly ITenantContext? _tenant;

        /// <param name="tenant">The signed-in user's tenant. Null (design time, tests) means no tenant: nothing is visible or writable.</param>
        public MySqlDBContext(DbContextOptions<MySqlDBContext> options, ITenantContext? tenant = null) : base(options)
        {
            _tenant = tenant;
        }

        /// <summary>The tenant every query is limited to; read when each query runs (the model's filters point here).</summary>
        public string? CurrentTenantId => string.IsNullOrWhiteSpace(_tenant?.TenantId) ? null : _tenant!.TenantId;

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            TenantIsolation.EnforceAsync(this, CurrentTenantId, CancellationToken.None).GetAwaiter().GetResult();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            await TenantIsolation.EnforceAsync(this, CurrentTenantId, cancellationToken);
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        public DbSet<TimeSheet> TimeSheets { get; set; }

        public DbSet<ClassRoom> ClassRooms { get; set; }

        public DbSet<Salary> SalaryRooms { get; set; }

        public DbSet<Students> Students { get; set; }

        public DbSet<ClassRoomTimeSheet> ClassRoomTimeSheets { get; set; }

        public DbSet<TimesheetReview> TimesheetReviews { get; set; }

        public DbSet<TeacherClassMonthlyKPI> TeacherClassMonthlyKPIs { get; set; }

        public DbSet<KPICriteria> KPICriterias { get; set; }

        public DbSet<KPIScale> KPIScales { get; set; }

        public DbSet<TimeSheetSchedule> TimeSheetSchedules { get; set; }

        public DbSet<TimesheetPeriod> TimesheetPeriods { get; set; }

        public DbSet<TimesheetSubmission> TimesheetSubmissions { get; set; }

        public DbSet<AppNotification> Notifications { get; set; }

        public DbSet<Announcement> Announcements { get; set; }

        public DbSet<TaxContractType> TaxContractTypes { get; set; }

        public DbSet<TaxRule> TaxRules { get; set; }

        public DbSet<TeacherTaxProfile> TeacherTaxProfiles { get; set; }

        public DbSet<PayrollPayment> PayrollPayments { get; set; }
        public DbSet<KpiChangeRequest> KpiChangeRequests { get; set; }
        public DbSet<PayrollAdjustment> PayrollAdjustments { get; set; }

        public DbSet<RevenueEntry> RevenueEntries { get; set; }

        public DbSet<Position> Positions { get; set; }

        public DbSet<Employee> Employees { get; set; }

        public DbSet<EmployeeAssignment> EmployeeAssignments { get; set; }

        public DbSet<WorkShift> WorkShifts { get; set; }

        public DbSet<WorkScheduleRule> WorkScheduleRules { get; set; }

        public DbSet<WorkScheduleEntry> WorkScheduleEntries { get; set; }

        public DbSet<AuditEntry> AuditEntries { get; set; }

        public DbSet<WorkConflictReview> WorkConflictReviews { get; set; }

        public DbSet<ApprovalProcessSetting> ApprovalProcessSettings { get; set; }

        public DbSet<ApprovalDefinition> ApprovalDefinitions { get; set; }

        public DbSet<ApprovalDefinitionVersion> ApprovalDefinitionVersions { get; set; }

        public DbSet<ApprovalLevel> ApprovalLevels { get; set; }

        public DbSet<ApprovalInstance> ApprovalInstances { get; set; }

        public DbSet<ApprovalInstanceUnit> ApprovalInstanceUnits { get; set; }

        public DbSet<ApprovalTask> ApprovalTasks { get; set; }

        public DbSet<ApprovalTaskCandidate> ApprovalTaskCandidates { get; set; }

        public DbSet<ApprovalAction> ApprovalActions { get; set; }

        public DbSet<ApprovalShadowRun> ApprovalShadowRuns { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Indexes backing the list/filter queries (timesheet by date, schedules by date/teacher/classroom).
            modelBuilder.Entity<TimeSheet>().HasIndex(e => e.Date);
            modelBuilder.Entity<TimeSheet>().Property(e => e.CompletedBy).HasMaxLength(256);
            modelBuilder.Entity<ClassRoom>().HasIndex(e => e.TeacherId);
            modelBuilder.Entity<TimeSheetSchedule>(entity =>
            {
                entity.HasIndex(e => e.ScheduledDate);
                entity.HasIndex(e => e.TeacherId);
                entity.HasIndex(e => e.ClassroomId);
            });

            modelBuilder.Entity<TeacherClassMonthlyKPI>(entity =>
            {
                entity.HasIndex(e => new { e.ClassroomId, e.Year, e.Month }).IsUnique();
                entity.HasOne(e => e.ClassRoom)
                      .WithMany()
                      .HasForeignKey(e => e.ClassroomId);
            });

            modelBuilder.Entity<ClassRoomTimeSheet>(ct =>
            {
                ct.ToTable("ClassRoomTimeSheets");
                ct.HasIndex(x => x.TeacherId);
                ct.HasOne(x => x.TimeSheet).WithMany().HasForeignKey(x => x.TimeSheetId);
                ct.HasOne(x => x.ClassRoom).WithMany().HasForeignKey(x => x.ClassRoomId);
            });

            modelBuilder.Entity<TimesheetPeriod>().HasIndex(e => new { e.TenantId, e.Year, e.Month }).IsUnique();
            modelBuilder.Entity<TimesheetSubmission>().HasIndex(e => new { e.TeacherId, e.Year, e.Month }).IsUnique();
            modelBuilder.Entity<AppNotification>().HasIndex(e => new { e.RecipientUserId, e.IsRead });
            modelBuilder.Entity<AppNotification>().Property(e => e.TargetRoute).HasMaxLength(100);
            modelBuilder.Entity<AppNotification>().Property(e => e.TargetQuery).HasMaxLength(300);
            modelBuilder.Entity<AppNotification>().HasIndex(e => e.AnnouncementId);
            modelBuilder.Entity<Announcement>().HasIndex(e => e.TenantId);

            modelBuilder.Entity<Salary>()
            .Property(p => p.Money)
            .HasColumnType("decimal(18,4)")
            .IsRequired();

            modelBuilder.Entity<TimesheetReview>()
            .Property(p => p.Progress)
            .HasColumnType("decimal(18,2)")
            .IsRequired(false);

            modelBuilder.Entity<StudentClasses>(sc =>
            {
                sc.ToTable("StudentClasses");
                sc.HasOne(x => x.ClassRoom).WithMany().HasForeignKey(x => x.ClassId);
                sc.HasOne(x => x.Students).WithMany().HasForeignKey(x => x.StudentId);
            });

            modelBuilder.Entity<TaxContractType>().HasIndex(e => new { e.TenantId, e.Code }).IsUnique();
            modelBuilder.Entity<TaxRule>(entity =>
            {
                entity.HasIndex(e => new { e.ContractTypeId, e.EffectiveYear, e.EffectiveMonth }).IsUnique();
                entity.Property(e => e.Rate).HasColumnType("decimal(9,6)");
                entity.Property(e => e.Threshold).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PersonalDeduction).HasColumnType("decimal(18,2)");
                entity.Property(e => e.DependentDeduction).HasColumnType("decimal(18,2)");
                entity.Property(e => e.BracketsJson).HasColumnType("longtext");
            });
            modelBuilder.Entity<TeacherTaxProfile>().HasIndex(e => new { e.TeacherId, e.EffectiveYear, e.EffectiveMonth }).IsUnique();

            modelBuilder.Entity<PayrollPayment>(entity =>
            {
                entity.HasIndex(e => new { e.TeacherId, e.Year, e.Month }).IsUnique();
                entity.HasIndex(e => new { e.Year, e.Month });
                entity.Property(e => e.Gross).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Tax).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Net).HasColumnType("decimal(18,2)");
                entity.Property(e => e.LinesJson).HasColumnType("longtext");
                entity.Property(e => e.BaseGross).HasColumnType("decimal(18,2)");
                entity.Property(e => e.BaseTax).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PaidGross).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PaidTax).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PaidNet).HasColumnType("decimal(18,2)");
            });
            modelBuilder.Entity<PayrollAdjustment>(entity =>
            {
                entity.HasIndex(e => e.PaymentId);
                entity.HasIndex(e => new { e.TeacherId, e.Year, e.Month });
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Reason).HasMaxLength(500);
            });
            modelBuilder.Entity<KpiChangeRequest>(entity =>
            {
                entity.HasIndex(e => new { e.Year, e.Month, e.Status });
                entity.HasIndex(e => new { e.ClassroomId, e.Year, e.Month });
                entity.Property(e => e.Reason).HasMaxLength(500);
                entity.Property(e => e.Note).HasMaxLength(500);
                entity.Property(e => e.ReviewNote).HasMaxLength(500);
                entity.Property(e => e.RequestedBy).HasMaxLength(256);
                entity.Property(e => e.ReviewedBy).HasMaxLength(256);
            });
            modelBuilder.Entity<RevenueEntry>(entity =>
            {
                entity.HasIndex(e => new { e.Year, e.Month });
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            });

            // Phase 4: names of tenant-scoped uniqueness (a class code, a tax code, a month's lock are unique per tenant).
            modelBuilder.Entity<ClassRoom>().HasIndex(e => new { e.TenantId, e.ClassCode }).IsUnique();

            // HR extension, Phase 1: units (ids of the Auth service), employees, positions and their assignments.
            modelBuilder.Entity<ClassRoom>().HasIndex(e => new { e.TenantId, e.OrgUnitId });
            modelBuilder.Entity<ClassRoom>().Property(e => e.DeliveryMode).HasDefaultValue(DeliveryModeEnums.AtCenter);
            modelBuilder.Entity<Students>().HasIndex(e => new { e.TenantId, e.OrgUnitId });
            modelBuilder.Entity<Position>(entity =>
            {
                entity.Property(e => e.Code).HasMaxLength(30);
                entity.Property(e => e.Name).HasMaxLength(100);
                entity.HasIndex(e => new { e.TenantId, e.Code }).IsUnique();
            });
            modelBuilder.Entity<Employee>(entity =>
            {
                entity.Property(e => e.Code).HasMaxLength(30);
                entity.Property(e => e.FullName).HasMaxLength(150);
                entity.Property(e => e.Note).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.Code }).IsUnique();
                // A login belongs to at most one employee of the tenant (NULL, no login, may repeat).
                entity.HasIndex(e => new { e.TenantId, e.UserId }).IsUnique();
            });
            modelBuilder.Entity<EmployeeAssignment>(entity =>
            {
                entity.Property(e => e.EffectiveFrom).HasColumnType("date");
                entity.Property(e => e.EffectiveTo).HasColumnType("date");
                entity.Property(e => e.Note).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.OrgUnitId, e.EffectiveFrom });
                entity.HasIndex(e => e.EmployeeId);
                entity.HasOne<Employee>().WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Position>().WithMany().HasForeignKey(e => e.PositionId).OnDelete(DeleteBehavior.Restrict);
            });

            // HR extension, Phase 2: shifts, weekly rules, stored exceptions and one-off shifts, audit trail, reviewed overlaps.
            // No foreign keys: employees, positions and units belong to other modules (or to the Auth service), so the
            // handlers check them; this also keeps the module movable.
            modelBuilder.Entity<WorkShift>(entity =>
            {
                entity.Property(e => e.Code).HasMaxLength(30);
                entity.Property(e => e.Name).HasMaxLength(100);
                entity.Property(e => e.TimeZoneId).HasMaxLength(64);
                entity.Property(e => e.StartTime).HasColumnType("time");
                entity.Property(e => e.EndTime).HasColumnType("time");
                entity.Property(e => e.ValidFrom).HasColumnType("date");
                entity.Property(e => e.ValidTo).HasColumnType("date");
                entity.HasIndex(e => new { e.TenantId, e.Code }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.OrgUnitId });
            });
            modelBuilder.Entity<WorkScheduleRule>(entity =>
            {
                entity.Property(e => e.ShiftName).HasMaxLength(100);
                entity.Property(e => e.TimeZoneId).HasMaxLength(64);
                entity.Property(e => e.StartTime).HasColumnType("time");
                entity.Property(e => e.EndTime).HasColumnType("time");
                entity.Property(e => e.EffectiveFrom).HasColumnType("date");
                entity.Property(e => e.EffectiveTo).HasColumnType("date");
                entity.Property(e => e.Note).HasMaxLength(500);
                // Optimistic concurrency: the handler raises Version, a second editor of the same version loses (409).
                entity.Property(e => e.Version).IsConcurrencyToken();
                entity.HasIndex(e => new { e.TenantId, e.EmployeeId, e.EffectiveFrom });
                entity.HasIndex(e => new { e.TenantId, e.OrgUnitId });
            });
            modelBuilder.Entity<WorkScheduleEntry>(entity =>
            {
                entity.Property(e => e.SourceKey).HasMaxLength(100);
                entity.Property(e => e.ShiftName).HasMaxLength(100);
                entity.Property(e => e.TimeZoneId).HasMaxLength(64);
                entity.Property(e => e.StartTime).HasColumnType("time");
                entity.Property(e => e.EndTime).HasColumnType("time");
                entity.Property(e => e.WorkDate).HasColumnType("date");
                entity.Property(e => e.CancelReason).HasMaxLength(500);
                entity.Property(e => e.Note).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.SourceKey }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.EmployeeId, e.WorkDate });
                entity.HasIndex(e => new { e.TenantId, e.OrgUnitId, e.WorkDate });
            });
            modelBuilder.Entity<AuditEntry>(entity =>
            {
                entity.Property(e => e.ActorName).HasMaxLength(150);
                entity.Property(e => e.Module).HasMaxLength(50);
                entity.Property(e => e.EntityType).HasMaxLength(60);
                entity.Property(e => e.EntityKey).HasMaxLength(100);
                entity.Property(e => e.Action).HasMaxLength(40);
                entity.Property(e => e.Summary).HasMaxLength(500);
                entity.Property(e => e.Before).HasMaxLength(2000);
                entity.Property(e => e.After).HasMaxLength(2000);
                entity.Property(e => e.Reason).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.OccurredAtUtc });
                entity.HasIndex(e => new { e.TenantId, e.Module, e.OccurredAtUtc });
                entity.HasIndex(e => new { e.TenantId, e.EntityType, e.EntityKey });
                entity.HasIndex(e => new { e.TenantId, e.SubjectEmployeeId });
            });
            modelBuilder.Entity<WorkConflictReview>(entity =>
            {
                entity.Property(e => e.WorkSourceKey).HasMaxLength(100);
                entity.Property(e => e.ReviewedBy).HasMaxLength(64);
                entity.Property(e => e.Note).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.WorkSourceKey, e.TeachingScheduleId }).IsUnique();
            });

            // Approval management (module Approval): definitions, versions, levels, requests and their history. Users and
            // units belong to the Auth service (no foreign keys to them). Tables of one request point to it with
            // restricting foreign keys; ApprovalDefinitions.PublishedVersionId has none (it would be circular).
            modelBuilder.Entity<ApprovalProcessSetting>(entity =>
            {
                entity.Property(e => e.ProcessType).HasMaxLength(60);
                entity.Property(e => e.ScopeKey).HasMaxLength(40);
                entity.Property(e => e.Version).IsConcurrencyToken();
                entity.HasIndex(e => new { e.TenantId, e.ProcessType, e.ScopeKey }).IsUnique();
            });
            modelBuilder.Entity<ApprovalDefinition>(entity =>
            {
                entity.Property(e => e.ProcessType).HasMaxLength(60);
                entity.Property(e => e.ScopeKey).HasMaxLength(40);
                entity.Property(e => e.Name).HasMaxLength(150);
                entity.Property(e => e.Version).IsConcurrencyToken();
                entity.HasIndex(e => new { e.TenantId, e.ProcessType, e.ScopeKey }).IsUnique();
            });
            modelBuilder.Entity<ApprovalDefinitionVersion>(entity =>
            {
                entity.Property(e => e.OnBehalfReasonCodes).HasMaxLength(100);
                entity.Property(e => e.Version).IsConcurrencyToken();
                entity.HasIndex(e => new { e.DefinitionId, e.VersionNo }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.Status });
                entity.HasOne<ApprovalDefinition>().WithMany().HasForeignKey(e => e.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ApprovalLevel>(entity =>
            {
                entity.Property(e => e.Label).HasMaxLength(100);
                entity.Property(e => e.UserIds).HasMaxLength(400);
                entity.Property(e => e.RoleCodes).HasMaxLength(300);
                entity.Property(e => e.ResolverCode).HasMaxLength(60);
                entity.HasIndex(e => new { e.DefinitionVersionId, e.Order }).IsUnique();
                entity.HasIndex(e => new { e.DefinitionVersionId, e.StepKey }).IsUnique();
                entity.HasOne<ApprovalDefinitionVersion>().WithMany().HasForeignKey(e => e.DefinitionVersionId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ApprovalInstance>(entity =>
            {
                entity.Property(e => e.ProcessType).HasMaxLength(60);
                entity.Property(e => e.BusinessKey).HasMaxLength(120);
                entity.Property(e => e.ActiveKey).HasMaxLength(200);
                entity.Property(e => e.OnBehalfReasonCode).HasMaxLength(30);
                entity.Property(e => e.OnBehalfNote).HasMaxLength(500);
                entity.Property(e => e.SnapshotJson).HasMaxLength(2000);
                entity.Property(e => e.SnapshotRevision).HasMaxLength(64);
                entity.Property(e => e.Version).IsConcurrencyToken();
                // One active request per business record (NULL, an ended attempt, may repeat).
                entity.HasIndex(e => new { e.TenantId, e.ActiveKey }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.ProcessType, e.BusinessKey, e.AttemptNo }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.Status });
                entity.HasIndex(e => new { e.TenantId, e.Year, e.Month });
                entity.HasOne<ApprovalDefinitionVersion>().WithMany().HasForeignKey(e => e.DefinitionVersionId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ApprovalInstanceUnit>(entity =>
            {
                entity.Property(e => e.Reason).HasMaxLength(500);
                entity.HasIndex(e => new { e.InstanceId, e.OrgUnitId }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.OrgUnitId });
                entity.HasOne<ApprovalInstance>().WithMany().HasForeignKey(e => e.InstanceId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ApprovalTask>(entity =>
            {
                entity.Property(e => e.LevelLabel).HasMaxLength(100);
                entity.Property(e => e.ResolutionSnapshot).HasMaxLength(2000);
                entity.Property(e => e.NeedsAssignmentReason).HasMaxLength(40);
                entity.Property(e => e.Version).IsConcurrencyToken();
                entity.HasIndex(e => new { e.InstanceId, e.LevelOrder }).IsUnique();
                entity.HasOne<ApprovalInstance>().WithMany().HasForeignKey(e => e.InstanceId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ApprovalTaskCandidate>(entity =>
            {
                entity.Property(e => e.AddReason).HasMaxLength(500);
                entity.Property(e => e.RemovedReason).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.UserId, e.IsCurrent });
                entity.HasIndex(e => new { e.TaskId, e.UserId, e.AddedAt }).IsUnique();
                entity.HasOne<ApprovalTask>().WithMany().HasForeignKey(e => e.TaskId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ApprovalAction>(entity =>
            {
                entity.Property(e => e.Reason).HasMaxLength(500);
                entity.Property(e => e.IdempotencyKey).HasMaxLength(80);
                entity.HasIndex(e => new { e.TenantId, e.IdempotencyKey }).IsUnique();
                entity.HasIndex(e => new { e.InstanceId, e.OccurredAt });
                entity.HasOne<ApprovalInstance>().WithMany().HasForeignKey(e => e.InstanceId).OnDelete(DeleteBehavior.Restrict);
            });

            // Evidence of Shadow mode (what the flow would have done); no foreign key, it has no business effect.
            modelBuilder.Entity<ApprovalShadowRun>(entity =>
            {
                entity.Property(e => e.ProcessType).HasMaxLength(60);
                entity.Property(e => e.BusinessKey).HasMaxLength(120);
                entity.Property(e => e.UnitIds).HasMaxLength(400);
                entity.Property(e => e.Outcome).HasMaxLength(40);
                entity.Property(e => e.ResolutionJson).HasMaxLength(4000);
                entity.HasIndex(e => new { e.TenantId, e.ProcessType, e.Year, e.Month });
            });

            // Every tenant-owned row: the TenantId column and the filter that limits queries to the signed-in tenant.
            TenantIsolation.Apply(modelBuilder, this);
        }
    }
}
