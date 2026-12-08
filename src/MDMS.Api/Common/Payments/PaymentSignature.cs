using System.Security.Cryptography;
using System.Text;

namespace MDMS.Api.Common.Payments;

public static class PaymentSignature
{
    public static bool VerifyCheckout(
        string orderId,
        string paymentId,
        string signature,
        string secret)
    {
        var message = $"{orderId}|{paymentId}";

        return Verify(
            Encoding.UTF8.GetBytes(message),
            signature,
            secret);
    }

    public static bool Verify(
        byte[] payload,
        string signature,
        string secret)
    {
        if (string.IsNullOrWhiteSpace(secret)
            || string.IsNullOrWhiteSpace(signature)
            || signature.Length != 64)
        {
            return false;
        }

        byte[] supplied;

        try
        {
            supplied = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        var expected = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            payload);

        return CryptographicOperations.FixedTimeEquals(
            expected,
            supplied);
    }
}