using Modules.Notification.Infrastructure;
using BuildingBlocks.Behaviors;
using Modules.Classroom.Infrastructure;
using Modules.Payroll.Infrastructure;
using Modules.Student.Infrastructure;
using Modules.Timesheet.Infrastructure;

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
                    typeof(NotificationModule).Assembly
                );
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
                cfg.AddOpenBehavior(typeof(UserContextPipelineBehavior<,>));
                cfg.AddOpenBehavior(typeof(UserReferenceBehavior<,>));
            });
            return services;
        }
    }
}
