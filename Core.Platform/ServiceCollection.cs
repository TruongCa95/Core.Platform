using Modules.Notification.Infrastructure;
using BuildingBlocks.Behaviors;
using Modules.Classroom.Infrastructure;
using Modules.Payroll.Infrastructure;
using Modules.Student.Infrastructure;
using Modules.Timesheet.Infrastructure;
using Modules.Organization.Infrastructure;
using Modules.Approval.Infrastructure;
using Modules.Audit.Infrastructure;
using Modules.WorkSchedule.Infrastructure;

namespace Core.Platform
{
    public static class ServiceCollection
    {
        /// <summary>
        /// Single MediatR registration for the whole host: every module that owns handlers is listed
        /// once here and the shared pipeline behaviors are applied once.
        /// </summary>
        public static IServiceCollection AddMediatRServices(this IServiceCollection services)
        {
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssemblies(
                    typeof(StudentModule).Assembly,
                    typeof(ClassroomModule).Assembly,
                    typeof(TimesheetModule).Assembly,
                    typeof(PayrollModule).Assembly,
                    typeof(NotificationModule).Assembly,
                    typeof(OrganizationModule).Assembly,
                    typeof(WorkScheduleModule).Assembly,
                    typeof(AuditModule).Assembly,
                    typeof(ApprovalModule).Assembly
                );
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
                cfg.AddOpenBehavior(typeof(UserContextPipelineBehavior<,>));
                cfg.AddOpenBehavior(typeof(UserReferenceBehavior<,>));
                cfg.AddOpenBehavior(typeof(OrgUnitReferenceBehavior<,>));
                cfg.AddOpenBehavior(typeof(UnitScopeBehavior<,>));
            });
            return services;
        }
    }
}
