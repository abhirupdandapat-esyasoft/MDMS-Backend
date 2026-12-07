
using System.Net.Http.Headers;
using System.Text;

using MDMS.Api.Configuration;

using Microsoft.Extensions.Options;

namespace MDMS.Api.Common.Extensions;

public static class RazorpayExtensions
{
    public static IServiceCollection AddMdmsRazorpay(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<RazorpayOptions>()
            .Bind(
                configuration.GetSection(
                    RazorpayOptions.SectionName))
            .Validate(
                options =>
                    !options.Enabled ||
                    (
                        options.KeyId.StartsWith(
                            "rzp_test_",
                            StringComparison.Ordinal) &&
                        !string.IsNullOrWhiteSpace(
                            options.KeySecret) &&
                        !string.IsNullOrWhiteSpace(
                            options.WebhookSecret) &&
                        options.TimeoutSeconds >= 5 &&
                        options.TimeoutSeconds <= 60
                    ),
                "Razorpay requires valid Test Mode configuration.")
            .ValidateOnStart();

        services.AddHttpClient(
            "Razorpay",
            (provider, client) =>
            {
                var options = provider
                    .GetRequiredService<IOptions<RazorpayOptions>>()
                    .Value;

                if (!options.Enabled)
                {
                    throw new InvalidOperationException(
                        "Razorpay integration is disabled.");
                }

                client.BaseAddress =
                    new Uri("https://api.razorpay.com/v1/");

                client.Timeout =
                    TimeSpan.FromSeconds(
                        options.TimeoutSeconds);

                var credentials =
                    $"{options.KeyId}:{options.KeySecret}";

                var encodedCredentials =
                    Convert.ToBase64String(
                        Encoding.UTF8.GetBytes(credentials));

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue(
                        "Basic",
                        encodedCredentials);

                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue(
                        "application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(
                () => new HttpClientHandler
                {
                    AllowAutoRedirect = false
                });

        return services;
    }
}
