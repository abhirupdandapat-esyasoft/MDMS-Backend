using System.Security.Cryptography;
using System.Text;

using MDMS.Api.Common.Payments;

using Xunit;

namespace MDMS.Api.Tests.Payments;

public class PaymentSignatureTests
{
    private const string Secret =
        "test-only-secret";

    private static string Sign(string message)
    {
        return Convert.ToHexString(
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(Secret),
                Encoding.UTF8.GetBytes(message)));
    }

    [Fact]
    public void ValidCheckoutSignature_IsAccepted()
    {
        var signature =
            Sign("order_test|pay_test");

        Assert.True(
            PaymentSignature.VerifyCheckout(
                "order_test",
                "pay_test",
                signature,
                Secret));
    }

    [Fact]
    public void ModifiedPaymentId_IsRejected()
    {
        var signature =
            Sign("order_test|pay_test");

        Assert.False(
            PaymentSignature.VerifyCheckout(
                "order_test",
                "pay_modified",
                signature,
                Secret));
    }

    [Fact]
    public void ModifiedOrderId_IsRejected()
    {
        var signature =
            Sign("order_test|pay_test");

        Assert.False(
            PaymentSignature.VerifyCheckout(
                "order_modified",
                "pay_test",
                signature,
                Secret));
    }

    [Fact]
    public void WrongSecret_IsRejected()
    {
        var signature =
            Sign("order_test|pay_test");

        Assert.False(
            PaymentSignature.VerifyCheckout(
                "order_test",
                "pay_test",
                signature,
                "wrong-secret"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("xyz")]
    public void MalformedSignature_IsRejected(
        string signature)
    {
        Assert.False(
            PaymentSignature.VerifyCheckout(
                "order_test",
                "pay_test",
                signature,
                Secret));
    }

    [Fact]
    public void RawWebhookBody_IsVerified()
    {
        const string body =
            "{\"event\":\"payment.captured\"}";

        Assert.True(
            PaymentSignature.Verify(
                Encoding.UTF8.GetBytes(body),
                Sign(body),
                Secret));
    }

    [Fact]
    public void ModifiedWebhookBody_IsRejected()
    {
        const string body =
            "{\"event\":\"payment.captured\"}";

        const string modified =
            "{\"event\": \"payment.captured\"}";

        Assert.False(
            PaymentSignature.Verify(
                Encoding.UTF8.GetBytes(modified),
                Sign(body),
                Secret));
    }
}