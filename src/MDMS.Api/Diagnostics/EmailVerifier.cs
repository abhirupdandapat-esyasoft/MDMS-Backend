using MDMS.Api.Common.Email;
using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Diagnostics;

public static class EmailVerifier
{
    public static async Task<bool> RunAsync(
        IServiceProvider services,
        CancellationToken ct = default)
    {
        var emailService = services
            .GetRequiredService<IEmailService>();

        var options = services
            .GetRequiredService<IOptions<SmtpOptions>>()
            .Value;

        if (string.IsNullOrWhiteSpace(
                options.TestRecipient))
        {
            throw new InvalidOperationException(
                "Configure Smtp:TestRecipient first.");
        }

        Console.WriteLine(
            "Starting MDMS SMTP verification...");

        var email = EmailTemplates.CreateTestEmail(
            options.TestRecipient);

        var result = await emailService.SendAsync(
            email,
            ct);

        Console.WriteLine(
            $"Delivery ID: {result.DeliveryId}");

        Console.WriteLine(
            $"SMTP accepted: {result.Accepted}");

        Console.WriteLine(
            $"Status recorded: {result.StatusRecorded}");

        if (result.Accepted && result.StatusRecorded)
        {
            Console.WriteLine(
                "SMTP VERIFICATION PASSED");

            return true;
        }

        Console.WriteLine(
            $"SMTP VERIFICATION FAILED: " +
            $"{result.ErrorMessage ?? "Delivery log update failed."}");

        return false;
    }
}