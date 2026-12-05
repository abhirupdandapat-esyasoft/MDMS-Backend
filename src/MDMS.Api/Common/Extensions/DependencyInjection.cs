using MDMS.Api.Middleware;
using MDMS.Api.Repositories.Implementations;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Implementations;
using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.Common.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped(
            typeof(IRepository<>),
            typeof(Repository<>));

        services.AddScoped<
            IUserRepository,
            UserRepository>();

        services.AddScoped<
            IMeterRepository,
            MeterRepository>();

        services.AddScoped<
            IUnitOfWork,
            UnitOfWork>();

        services.AddScoped<
            IMeterService,
            MeterService>();

        services.AddScoped<
            IReadService,
            ReadService>();

        services.AddScoped<
            IMeterManagementService,
            MeterManagementService>();

        services.AddScoped<
            INotificationService,
            NotificationService>();

        services.AddScoped<
            IAlertService,
            AlertService>();

        services.AddScoped<
            IUserPreferenceService,
            UserPreferenceService>();

        services.AddProblemDetails();

        services.AddScoped<
            IZoneMapService,
            ZoneMapService>();

        services.AddExceptionHandler<
            GlobalExceptionHandler>();

        services.AddScoped<
            IZoneManagementService,
            ZoneManagementService>();

        services.AddScoped<
            ICustomerManagementService,
            CustomerManagementService>();

        services.AddScoped<
            IUserManagementService,
            UserManagementService>();

        services.AddScoped<
            IProfileSettingsService,
            ProfileSettingsService>();

        services.AddScoped<
            ICsvImportService,
            CsvImportService>();

        services.AddScoped<
            IBulkMeterService,
            BulkMeterService>();

        services.AddScoped<
            IReportService,
            ReportService>();

        services.AddScoped<
            IConsumptionService,
            ConsumptionService>();
            
        services.AddScoped<
            IDashboardService,
            DashboardService>();

        services.AddScoped<
            IHeatmapService,
            HeatmapService>();
        return services;
    }
}