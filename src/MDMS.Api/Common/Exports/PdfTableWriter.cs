using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

namespace MDMS.Api.Common.Exports;

public static class PdfTableWriter
{
    public static byte[] Write(
        string title,
        IEnumerable<string> details,
        string[] headers,
        IEnumerable<string?[]> rows)
    {
        var document = new Document();

        document.Info.Title = title;
        document.Info.Author = "MDMS";

        var normal = document.Styles["Normal"]!;

        normal.Font.Name = "Arial";
        normal.Font.Size = 9;

        var section = document.AddSection();

        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.Orientation =
            Orientation.Landscape;

        section.PageSetup.TopMargin =
            Unit.FromCentimeter(1.5);

        section.PageSetup.BottomMargin =
            Unit.FromCentimeter(1.5);

        section.PageSetup.LeftMargin =
            Unit.FromCentimeter(1.2);

        section.PageSetup.RightMargin =
            Unit.FromCentimeter(1.2);

        var heading = section.AddParagraph(
            "MDMS | Meter Data Management System");

        heading.Format.Font.Size = 11;
        heading.Format.Font.Bold = true;

        heading.Format.Font.Color =
            Color.FromRgb(37, 99, 235);

        var titleParagraph =
            section.AddParagraph(title);

        titleParagraph.Format.Font.Size = 20;
        titleParagraph.Format.Font.Bold = true;

        titleParagraph.Format.SpaceAfter =
            Unit.FromPoint(12);

        foreach (var detail in details)
        {
            var paragraph =
                section.AddParagraph(detail);

            paragraph.Format.SpaceAfter =
                Unit.FromPoint(4);
        }

        section.AddParagraph().Format.SpaceAfter =
            Unit.FromPoint(6);

        var table = section.AddTable();

        table.Borders.Width = Unit.FromPoint(0.4);

        table.Borders.Color =
            Color.FromRgb(210, 215, 225);

        foreach (var header in headers)
        {
            table.AddColumn(
                Unit.FromCentimeter(
                    26.5 / headers.Length));
        }

        var headerRow = table.AddRow();

        headerRow.HeadingFormat = true;
        headerRow.Format.Font.Bold = true;
        headerRow.Format.Font.Color = Colors.White;

        headerRow.Shading.Color =
            Color.FromRgb(30, 64, 175);

        for (int i = 0; i < headers.Length; i++)
        {
            headerRow.Cells[i]
                .AddParagraph(headers[i]);
        }

        int index = 0;

        foreach (var values in rows)
        {
            var row = table.AddRow();

            row.Format.Font.Size = 8;

            if (index++ % 2 == 0)
            {
                row.Shading.Color =
                    Color.FromRgb(241, 245, 249);
            }

            for (int i = 0; i < headers.Length; i++)
            {
                row.Cells[i].AddParagraph(
                    i < values.Length
                        ? values[i] ?? ""
                        : "");
            }
        }

        var footer = section.Footers.Primary
            .AddParagraph();

        footer.Format.Alignment =
            ParagraphAlignment.Right;

        footer.AddText("MDMS | Page ");
        footer.AddPageField();
        footer.AddText(" of ");
        footer.AddNumPagesField();

        var renderer = new PdfDocumentRenderer
        {
            Document = document
        };

        renderer.RenderDocument();

        using var stream = new MemoryStream();

        renderer.PdfDocument.Save(stream, false);

        return stream.ToArray();
    }
}