using BuildingBlocks.Models;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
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

            // Every tenant-owned row: the TenantId column and the filter that limits queries to the signed-in tenant.
            TenantIsolation.Apply(modelBuilder, this);
        }
    }
}
