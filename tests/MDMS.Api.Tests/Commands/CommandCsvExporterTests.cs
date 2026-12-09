using System.Text;
using MDMS.Api.Common.Commands;
using MDMS.Api.Models;
using Xunit;

namespace MDMS.Api.Tests.Commands;

public sealed class CommandCsvExporterTests
{
    [Fact]
    public void Escape_Comma_IsQuoted() =>
        Assert.Equal("\"Hello,World\"", CommandCsvExporter.Escape("Hello,World"));

    [Fact]
    public void Escape_Quotes_AreDoubled() =>
        Assert.Equal("\"Hello \"\"World\"\"\"", CommandCsvExporter.Escape("Hello \"World\""));

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+1+1")]
    [InlineData("-1+1")]
    [InlineData("@SUM(A1:A2)")]
    [InlineData("  =1+1")]
    public void Escape_Formula_IsNeutralized(string value) =>
        Assert.StartsWith("\"'", CommandCsvExporter.Escape(value));

    [Fact]
    public void Escape_Null_ReturnsEmptyCell() =>
        Assert.Equal("\"\"", CommandCsvExporter.Escape(null));

    [Fact]
    public void Export_EmptyCommands_ContainsHeader()
    {
        var text = Encoding.UTF8.GetString(CommandCsvExporter.Export(Array.Empty<MeterCommand>()));
        Assert.Contains("\"Command ID\"", text);
        Assert.Contains("\"Meter Number\"", text);
        Assert.Contains("\"Result\"", text);
    }
}
