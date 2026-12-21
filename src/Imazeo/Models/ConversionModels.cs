namespace Imazeo.Models;

public class PdfLayout
{
    public string? Password { get; init; }
    public string? PaperSize { get; init; }
    public string? Orientation { get; init; }
    public double? MarginTop { get; init; }
    public double? MarginRight { get; init; }
    public double? MarginBottom { get; init; }
    public double? MarginLeft { get; init; }
    public bool? Preview { get; init; }
}

public sealed class ImagePdfInput : PdfLayout
{
    public string? ImageId { get; init; }
    public string? Url { get; init; }
    public int? MaxOutputBytes { get; init; }
    public TransformSpec? Transform { get; init; }
}

public abstract class WebPdfOptions : PdfLayout
{
    public PdfCaptureSelection? Capture { get; init; }
    public double? Scale { get; init; }
    public string? CssMedia { get; init; }
    public bool? PrintBackground { get; init; }
}

public sealed class HtmlPdfInput : WebPdfOptions
{
    public required string Html { get; init; }
    public string? Css { get; init; }
}

public sealed class WebsitePdfInput : WebPdfOptions
{
    public required string Url { get; init; }
    public string? Device { get; init; }
    public string? ColorScheme { get; init; }
    public bool? JavascriptEnabled { get; init; }
}

public sealed class PdfCaptureSelection
{
    public double? Scale { get; init; }
    public string? Mode { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
    public string? Selector { get; init; }
    public int? ClipX { get; init; }
    public int? ClipY { get; init; }
    public int? ClipWidth { get; init; }
    public int? ClipHeight { get; init; }
    public bool? JavascriptEnabled { get; init; }
    public bool? BlockTrackers { get; init; }
    public bool? AutoScroll { get; init; }
    public bool? FreezeAnimations { get; init; }
    public bool? OmitBackground { get; init; }
    public string? ColorScheme { get; init; }
    public bool? ReducedMotion { get; init; }
    public string? WaitUntil { get; init; }
    public int? WaitMs { get; init; }
}

public sealed class HtmlCaptureInput
{
    public required string Html { get; init; }
    public string? Css { get; init; }
    public double? Scale { get; init; }
    public string? Format { get; init; }
    public int? Quality { get; init; }
    public string? Mode { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
    public string? Selector { get; init; }
    public int? ClipX { get; init; }
    public int? ClipY { get; init; }
    public int? ClipWidth { get; init; }
    public int? ClipHeight { get; init; }
    public bool? FreezeAnimations { get; init; }
    public bool? OmitBackground { get; init; }
    public string? ColorScheme { get; init; }
    public bool? ReducedMotion { get; init; }
}

public sealed class DocxPdfOptions
{
    public int? Page { get; init; }
    public double? Scale { get; init; }
    public bool? FitSinglePage { get; init; }
    public bool? HonorWordPageBreaks { get; init; }
    public bool? RenderHeaders { get; init; }
    public bool? RenderFooters { get; init; }
    public bool? RenderFootnotes { get; init; }
    public bool? RenderEndnotes { get; init; }
    public bool? RepairBrokenRelationships { get; init; }
    public bool? UnwrapSdt { get; init; }
    public bool? CollapseMcAlternate { get; init; }
    public bool? IgnoreImageWrap { get; init; }
    public bool? IgnoreTableWrap { get; init; }
    public bool? ApplyWordChrome { get; init; }
    public bool? NormalizeTheme { get; init; }
    public bool? RenderChanges { get; init; }
}

public sealed class XlsxPdfOptions
{
    public int? Page { get; init; }
    public double? Scale { get; init; }
    public string? Engine { get; init; }
    public int? Sheet { get; init; }
    public string? RenderMode { get; init; }
    public string? Range { get; init; }
    public bool? ShowGridLines { get; init; }
    public string? PaperSize { get; init; }
}

public sealed class PptxPdfOptions
{
    public int? Page { get; init; }
    public double? Scale { get; init; }
    public string? Engine { get; init; }
}
