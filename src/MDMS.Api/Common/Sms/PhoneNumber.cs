using System.Text.RegularExpressions;

namespace MDMS.Api.Common.Sms;

public static class PhoneNumber
{
    public static string? NormalizeIndianMobile(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var number = value
            .Trim()
            .Replace(" ", "")
            .Replace("-", "");

        if (number.StartsWith("+91"))
        {
            number = number[3..];
        }
        else if (
            number.Length == 12 &&
            number.StartsWith("91"))
        {
            number = number[2..];
        }

        if (!Regex.IsMatch(
            number,
            @"\A[6-9][0-9]{9}\z"))
        {
            return null;
        }

        return "+91" + number;
    }
}