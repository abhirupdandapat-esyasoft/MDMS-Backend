using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Services.Implementations;

namespace MDMS.Api.Common.Extensions;

public static class SmsExtensions
{
    public static IServiceCollection AddMdmsSms(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SmsOptions>(
            configuration.GetSection(
                SmsOptions.SectionName));

        services.AddHttpClient<
            ISmsService,
            TextBeeSmsService>(client =>
        {
            client.BaseAddress = new Uri(
                "https://api.textbee.dev/api/v1/");

            client.Timeout =
                TimeSpan.FromSeconds(15);
        })
        .ConfigurePrimaryHttpMessageHandler(
            () => new HttpClientHandler
            {
                AllowAutoRedirect = false
            });

        return services;
    }
}