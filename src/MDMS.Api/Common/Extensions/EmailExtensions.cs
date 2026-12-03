using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Services.Implementations;

namespace MDMS.Api.Common.Extensions;

public static class EmailExtensions
{
    public static IServiceCollection AddMdmsEmail(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SmtpOptions>(
            configuration.GetSection(
                SmtpOptions.SectionName));

        services.AddScoped<
            IEmailService,
            SmtpEmailService>();

        return services;
    }
}