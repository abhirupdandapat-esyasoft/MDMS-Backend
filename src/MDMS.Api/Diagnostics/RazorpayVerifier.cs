
using System.Net.Http.Json;
using System.Text.Json;

using MDMS.Api.Configuration;

using Microsoft.Extensions.Options;

namespace MDMS.Api.Diagnostics;

public static class RazorpayVerifier
{
    public static async Task<bool> RunAsync(
        IServiceProvider services,
        CancellationToken ct = default)
    {
        var options = services
            .GetRequiredService<IOptions<RazorpayOptions>>()
            .Value;

        if (!options.Enabled)
        {
            Console.WriteLine(
                "Razorpay integration is disabled.");

            return false;
        }

        if (!options.KeyId.StartsWith(
                "rzp_test_",
                StringComparison.Ordinal))
        {
            Console.WriteLine(
                "Only Razorpay Test Mode is permitted.");

            return false;
        }

        var factory = services
            .GetRequiredService<IHttpClientFactory>();

        using var client =
            factory.CreateClient("Razorpay");

        var receipt =
            $"mdms_test_{Guid.NewGuid():N}"[..30];

        const int amount = 1000;

        try
        {
            Console.WriteLine(
                "Connecting to Razorpay Test Mode...");

            using var createResponse =
                await client.PostAsJsonAsync(
                    "orders",
                    new
                    {
                        amount,
                        currency = "INR",
                        receipt
                    },
                    ct);

            if (!createResponse.IsSuccessStatusCode)
            {
                Console.WriteLine(
                    $"Order creation failed. HTTP {(int)createResponse.StatusCode}");

                return false;
            }

            using var createdOrder =
                JsonDocument.Parse(
                    await createResponse.Content
                        .ReadAsStringAsync(ct));

            var root = createdOrder.RootElement;

            var orderId =
                root.GetProperty("id").GetString();

            if (string.IsNullOrWhiteSpace(orderId) ||
                !orderId.StartsWith(
                    "order_",
                    StringComparison.Ordinal))
            {
                Console.WriteLine(
                    "Invalid order ID received.");

                return false;
            }

            Console.WriteLine(
                $"Order created: {orderId}");

            using var fetchResponse =
                await client.GetAsync(
                    $"orders/{Uri.EscapeDataString(orderId)}",
                    ct);

            if (!fetchResponse.IsSuccessStatusCode)
            {
                Console.WriteLine(
                    $"Order fetch failed. HTTP {(int)fetchResponse.StatusCode}");

                return false;
            }

            using var fetchedOrder =
                JsonDocument.Parse(
                    await fetchResponse.Content
                        .ReadAsStringAsync(ct));

            var order = fetchedOrder.RootElement;

            var fetchedId =
                order.GetProperty("id").GetString();

            var fetchedAmount =
                order.GetProperty("amount").GetInt32();

            var currency =
                order.GetProperty("currency").GetString();

            var status =
                order.GetProperty("status").GetString();

            var fetchedReceipt =
                order.GetProperty("receipt").GetString();

            var amountPaid =
                order.GetProperty("amount_paid").GetInt32();

            if (fetchedId != orderId ||
                fetchedAmount != amount ||
                currency != "INR" ||
                fetchedReceipt != receipt ||
                status != "created" ||
                amountPaid != 0)
            {
                Console.WriteLine(
                    "Razorpay order verification failed.");

                return false;
            }

            Console.WriteLine(
                $"Order ID: {fetchedId}");

            Console.WriteLine(
                $"Amount: INR {fetchedAmount / 100m:F2}");

            Console.WriteLine(
                $"Currency: {currency}");

            Console.WriteLine(
                $"Status: {status}");

            Console.WriteLine(
                $"Receipt: {fetchedReceipt}");

            Console.WriteLine(
                "Razorpay connectivity verification PASSED.");

            Console.WriteLine(
                "No real money was charged.");

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Razorpay verification failed: {ex.GetType().Name}");

            return false;
        }
    }
}
