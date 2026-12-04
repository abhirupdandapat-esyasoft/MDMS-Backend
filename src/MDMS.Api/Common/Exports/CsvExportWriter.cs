using System.Globalization;
using System.Text;
using CsvHelper;

namespace MDMS.Api.Common.Exports;

public static class CsvExportWriter
{
    public static byte[] Write<T>(
        string[] headers,
        IEnumerable<T> rows,
        Func<T, string?[]> project)
    {
        using var writer = new StringWriter(
            CultureInfo.InvariantCulture);

        using var csv = new CsvWriter(
            writer,
            CultureInfo.InvariantCulture);

        foreach (var header in headers)
        {
            csv.WriteField(header);
        }

        csv.NextRecord();

        foreach (var row in rows)
        {
            foreach (var value in project(row))
            {
                csv.WriteField(SafeCell(value));
            }

            csv.NextRecord();
        }

        csv.Flush();

        return Encoding.UTF8.GetPreamble()
            .Concat(
                Encoding.UTF8.GetBytes(
                    writer.ToString()))
            .ToArray();
    }

    private static string SafeCell(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        var trimmed = value.TrimStart();

        if (value[0] is '\t' or '\r' or '\n' ||
            (trimmed.Length > 0 &&
             trimmed[0] is '=' or '+' or '-' or '@'))
        {
            return "'" + value;
        }

        return value;
    }
}