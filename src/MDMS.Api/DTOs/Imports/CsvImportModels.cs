using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Imports;

public sealed class CsvImportRequest
{
    [Required]
    [MaxLength(262144)]
    public string Csv { get; set; } = "";
}

public sealed record CsvImportRow(
    int RowNumber,
    string[] Cells,
    List<string> Errors);

public sealed record CsvImportResult(
    string[] Columns,
    List<CsvImportRow> Rows,
    int Imported = 0,
    int EmailsAccepted = 0);