using PdfSharp.Fonts;

namespace MDMS.Api.Common.Exports;

/// <summary>
/// Resolves PDFsharp Core font requests to the DejaVu fonts installed in the API image.
/// </summary>
public sealed class DejaVuFontResolver : IFontResolver
{
    private const string FontDirectory =
        "/usr/share/fonts/truetype/dejavu";

    public FontResolverInfo? ResolveTypeface(
        string familyName,
        bool bold,
        bool italic)
    {
        var family = familyName.Equals(
            "Courier New",
            StringComparison.OrdinalIgnoreCase)
            ? "DejaVuSansMono"
            : "DejaVuSans";

        var faceName = family + (bold ? "-Bold" : string.Empty);
        return new FontResolverInfo(
            faceName,
            mustSimulateBold: false,
            mustSimulateItalic: italic);
    }

    public byte[]? GetFont(string faceName)
    {
        var fileName = faceName switch
        {
            "DejaVuSans" => "DejaVuSans.ttf",
            "DejaVuSans-Bold" => "DejaVuSans-Bold.ttf",
            "DejaVuSansMono" => "DejaVuSansMono.ttf",
            "DejaVuSansMono-Bold" => "DejaVuSansMono-Bold.ttf",
            _ => null
        };

        return fileName is null
            ? null
            : File.ReadAllBytes(
                Path.Combine(FontDirectory, fileName));
    }
}
