using Domain.Entities.TimeSheet;
using Domain.Repositories;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Infrastructure.Database;
using Infrastructure.Email;
using Infrastructure.Identity;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        /// <summary>
        /// Registers the MySQL DbContext, the generic repositories and the unit of work.
        /// </summary>
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString)
        {
            // The connection string (with its password) is never in appsettings: user-secrets locally, the environment
            // (ConnectionStrings__CorePlatformConnectionString) elsewhere.
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:CorePlatformConnectionString is not set. Locally: dotnet user-secrets set " +
                    "\"ConnectionStrings:CorePlatformConnectionString\" \"...\" --project Core.Platform. Elsewhere: the " +
                    "environment variable ConnectionStrings__CorePlatformConnectionString from the secret store.");
            }

            services.AddDbContext<MySqlDBContext>(options =>
                options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));
            services.AddScoped<ITenantInitializer, TenantInitializer>();

            services.AddScoped<IRepository<TimeSheet>, Repository<TimeSheet>>();
            services.AddScoped<IRepository<Students>, Repository<Students>>();
            services.AddScoped<IRepository<ClassRoom>, Repository<ClassRoom>>();
            services.AddScoped<IRepository<ClassRoomTimeSheet>, Repository<ClassRoomTimeSheet>>();
            services.AddScoped<IRepository<Salary>, Repository<Salary>>();
            services.AddScoped<IRepository<TimesheetReview>, Repository<TimesheetReview>>();
            services.AddScoped<IRepository<StudentClasses>, Repository<StudentClasses>>();
            services.AddScoped<IRepository<TeacherClassMonthlyKPI>, Repository<TeacherClassMonthlyKPI>>();
            services.AddScoped<IRepository<KPICriteria>, Repository<KPICriteria>>();
            services.AddScoped<IRepository<KPIScale>, Repository<KPIScale>>();
            services.AddScoped<IRepository<TimesheetPeriod>, Repository<TimesheetPeriod>>();
            services.AddScoped<IRepository<TimesheetSubmission>, Repository<TimesheetSubmission>>();
            services.AddScoped<IRepository<AppNotification>, Repository<AppNotification>>();
            services.AddScoped<IRepository<Announcement>, Repository<Announcement>>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Users come from the auth service's internal directory API, never its tables.
            services.AddScoped<IUserDirectory, AuthServiceUserDirectory>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            // Singleton: it holds no per-request state, and notification mail is sent in the background after the request ends.
            services.AddSingleton<IEmailSender, SmtpEmailSender>();

            return services;
        }
    }
}
