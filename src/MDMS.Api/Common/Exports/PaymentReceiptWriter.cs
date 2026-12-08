
using System.Globalization;

using MDMS.Api.DTOs.Payments;

using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

using QRCoder;

namespace MDMS.Api.Common.Exports;

public static class PaymentReceiptWriter
{
    public static byte[] Write(
        PaymentReceiptData receipt,
        string verificationUrl)
    {
        var document = new Document();

        document.Info.Title =
            $"Payment Receipt - {receipt.ReceiptNumber}";

        document.Info.Author = "MDMS";

        var normal = document.Styles["Normal"]!;

        normal.Font.Name = "Arial";
        normal.Font.Size = 10;

        var section = document.AddSection();

        section.PageSetup.PageFormat = PageFormat.A4;

        section.PageSetup.Orientation =
            Orientation.Portrait;

        section.PageSetup.TopMargin =
            Unit.FromCentimeter(1.8);

        section.PageSetup.BottomMargin =
            Unit.FromCentimeter(1.8);

        section.PageSetup.LeftMargin =
            Unit.FromCentimeter(2);

        section.PageSetup.RightMargin =
            Unit.FromCentimeter(2);

        var brand = section.AddParagraph(
            "MDMS | Meter Data Management System");

        brand.Format.Font.Bold = true;

        brand.Format.Font.Size = 12;

        brand.Format.Font.Color =
            Color.FromRgb(37, 99, 235);

        var title = section.AddParagraph(
            "PAYMENT RECEIPT");

        title.Format.Font.Size = 24;
        title.Format.Font.Bold = true;

        title.Format.SpaceBefore =
            Unit.FromPoint(12);

        title.Format.SpaceAfter =
            Unit.FromPoint(10);

        var status = section.AddParagraph(
            "VERIFIED PAYMENT");

        status.Format.Font.Bold = true;

        status.Format.Font.Color =
            Color.FromRgb(22, 101, 52);

        if (receipt.IsTestMode)
        {
            var test = section.AddParagraph(
                "TEST MODE - No real money was transferred.");

            test.Format.Font.Bold = true;

            test.Format.Font.Color =
                Color.FromRgb(180, 83, 9);

            test.Format.SpaceAfter =
                Unit.FromPoint(10);
        }

        var amount = section.AddParagraph(
            $"{receipt.Currency} " +
            receipt.Amount.ToString(
                "N2",
                CultureInfo.InvariantCulture));

        amount.Format.Font.Size = 28;

        amount.Format.Font.Bold = true;

        amount.Format.SpaceAfter =
            Unit.FromPoint(16);

        var table = section.AddTable();

        table.Borders.Width =
            Unit.FromPoint(0.4);

        table.Borders.Color =
            Color.FromRgb(215, 220, 230);

        table.AddColumn(
            Unit.FromCentimeter(5));

        table.AddColumn(
            Unit.FromCentimeter(12));

        AddRow(
            table,
            "Receipt number",
            receipt.ReceiptNumber);

        AddRow(
            table,
            "Customer",
            receipt.CustomerName);

        AddRow(
            table,
            "Bill number",
            receipt.BillNumber);

        AddRow(
            table,
            "Meter ID",
            receipt.MeterId);

        AddRow(
            table,
            "Billing period",
            $"{receipt.PeriodStart:dd MMM yyyy} - " +
            $"{receipt.PeriodEnd:dd MMM yyyy}");

        AddRow(
            table,
            "Payment gateway",
            "Razorpay");

        AddRow(
            table,
            "Payment method",
            receipt.Method);

        AddRow(
            table,
            "Payment reference",
            receipt.RazorpayPaymentId);

        AddRow(
            table,
            "Order reference",
            receipt.RazorpayOrderId);

        AddRow(
            table,
            "Verified at",
            receipt.VerifiedAt.ToString(
                "dd MMM yyyy HH:mm:ss",
                CultureInfo.InvariantCulture)
                + " UTC");

        AddRow(
            table,
            "Payment status",
            "Captured");

        var qrHeading = section.AddParagraph(
            "Verify this receipt");

        qrHeading.Format.Font.Bold = true;

        qrHeading.Format.SpaceBefore =
            Unit.FromPoint(18);

        qrHeading.Format.SpaceAfter =
            Unit.FromPoint(6);

        using var generator = new QRCodeGenerator();

        using var qrData = generator.CreateQrCode(
            verificationUrl,
            QRCodeGenerator.ECCLevel.Q);

        using var qrCode = new BitmapByteQRCode(qrData);

        var bitmap = qrCode.GetGraphic(8);

        var image = section.AddImage(
            "base64:" + Convert.ToBase64String(bitmap));

        image.LockAspectRatio = true;

        image.Width = Unit.FromCentimeter(3.5);

        var instruction = section.AddParagraph(
            "Scan the QR code or open the verification URL " +
            "to confirm the stored receipt details.");

        instruction.Format.SpaceBefore =
            Unit.FromPoint(8);

        instruction.Format.Font.Size = 9;

        var link = section.AddParagraph(
            verificationUrl);

        link.Format.Font.Size = 8;

        link.Format.Font.Color =
            Color.FromRgb(37, 99, 235);

        var note = section.AddParagraph(
            "This is a system-generated payment receipt. " +
            "No physical signature is required.");

        note.Format.SpaceBefore =
            Unit.FromPoint(12);

        note.Format.Font.Size = 9;

        var footer = section.Footers.Primary
            .AddParagraph();

        footer.Format.Alignment =
            ParagraphAlignment.Center;

        footer.Format.Font.Size = 8;

        footer.AddText("MDMS | Payment Receipt | Page ");

        footer.AddPageField();

        var renderer = new PdfDocumentRenderer
        {
            Document = document
        };

        renderer.RenderDocument();

        using var stream = new MemoryStream();

        renderer.PdfDocument.Save(stream, false);

        return stream.ToArray();
    }

    private static void AddRow(
        MigraDoc.DocumentObjectModel.Tables.Table table,
        string label,
        string value)
    {
        var row = table.AddRow();

        row.Cells[0].Shading.Color =
            Color.FromRgb(241, 245, 249);

        var heading = row.Cells[0].AddParagraph(label);

        heading.Format.Font.Bold = true;

        row.Cells[1].AddParagraph(value);

        row.TopPadding = Unit.FromPoint(5);

        row.BottomPadding = Unit.FromPoint(5);
    }
}
