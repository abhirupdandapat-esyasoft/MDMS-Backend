
using System.Globalization;
using System.Text.Json;

using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.Diagnostics;

public static class BillGenerationCommand
{
    public static async Task<int> RunAsync(
        IServiceProvider services,
        string month)
    {
        if (!DateOnly.TryParseExact(
            month + "-01",
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date))
        {
            Console.Error.WriteLine(
                "Invalid billing month. Use YYYY-MM.");

            return 1;
        }

        await using var scope =
            services.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IBillGenerationService>();

        try
        {
            var result = await service.GenerateAsync(
                date.Year,
                date.Month,
                actorId: null);

            Console.WriteLine(
                JsonSerializer.Serialize(
                    result,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    }));

            return result.Failed == 0 ? 0 : 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);

            return 1;
        }
    }
}
