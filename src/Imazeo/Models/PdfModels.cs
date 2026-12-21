using System.Text.Json;
using System.Text.Json.Serialization;

namespace Imazeo.Models;

/// <summary>Data always contains the PDF. A preview can also include a PNG and page information.</summary>
public sealed class PdfDocumentResult
{
    [JsonPropertyName("pdf")]
    public required byte[] Data { get; init; }
    public byte[]? FirstPage { get; init; }
    public int? PageCount { get; init; }
    public int? PreviewPageNumber { get; init; }
    [JsonIgnore]
    public string RequestId { get; internal set; } = "";
}

public sealed class PdfInspectionDetails
{
    public string? Title { get; init; }
    public string? Author { get; init; }
    public string? Subject { get; init; }
    public string? Keywords { get; init; }
    public bool Signed { get; init; }
    public long FileBytes { get; init; }
    public string? Version { get; init; }
    public string? Creator { get; init; }
    public string? Producer { get; init; }
    public string? CreatedAt { get; init; }
    public string? ModifiedAt { get; init; }
    public string? FormType { get; init; }
    public bool Tagged { get; init; }
    public bool Linearized { get; init; }
    public bool Portfolio { get; init; }
}

public sealed record PdfMetadataSource(string Title, string Author, string Subject, string Keywords,
    bool Signed, bool Encrypted);

/// <summary>Omit a field to retain its value or pass an empty string to clear it.</summary>
public sealed record PdfMetadata(string? Title = null, string? Author = null, string? Subject = null,
    string? Keywords = null);

public sealed record PdfFormOption(string Value, string Label);
public sealed record PdfFormField(string Name, string Type, JsonElement Value, bool Editable,
    string? Label, string? Reason, bool? Multiline, int? MaxLength, bool? Multiple,
    IReadOnlyList<PdfFormOption>? Options);
public sealed record PdfFormSource(IReadOnlyList<PdfFormField> Fields, bool Signed, bool Xfa);

/// <summary>Use a string, boolean, string array or explicit null as appropriate for the field.</summary>
public sealed record PdfFormChange(string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] object? Value);

public sealed record PdfThumbnails(int MaxPages, IReadOnlyList<byte[]?> Thumbnails);
public sealed record PdfPageSource(int PageNumber, int PageCount, byte[] Png);
public sealed record PdfExtractedImage(int Page, int Width, int Height, byte[] Png);
public sealed record PdfImages(IReadOnlyList<PdfExtractedImage> Images);
public sealed record PdfPart(int Start, int End, byte[] Pdf);
public sealed record PdfSplit(IReadOnlyList<PdfPart> Parts);

/// <summary>Page and source are one-based. Rotation is 0, 90, 180 or 270 degrees.</summary>
public sealed record PdfPageEdit(int Page, int Rotation = 0, int Source = 1);

/// <summary>Edges in thousandths of the displayed page from its top left.</summary>
public sealed record PdfBox(int Left, int Top, int Right, int Bottom);
public sealed record PdfRedactionBox(int Page, int Left, int Top, int Right, int Bottom);

public sealed record PdfResizeOptions(string PageSize, string? Orientation = null, double? WidthMm = null,
    double? HeightMm = null, string? Scaling = null, string? Ranges = null);

public sealed record PdfPageNumbersOptions(string? Position = null, string? NumberFormat = null,
    int? StartNumber = null, string? Font = null, int? FontSize = null,
    string? Color = null, string? Ranges = null);

public abstract class PdfWatermark
{
    private protected PdfWatermark() { }
    public string? Position { get; init; }
    /// <summary>Opacity from 1 to 100 percent.</summary>
    public int? Opacity { get; init; }
    public int? Rotation { get; init; }
    public string? Ranges { get; init; }
}

public sealed class PdfTextWatermark : PdfWatermark
{
    public required string Text { get; init; }
    public string? Font { get; init; }
    public int? FontSize { get; init; }
    public string? Color { get; init; }
}

public sealed class PdfImageWatermark : PdfWatermark
{
    public required UploadSource Image { get; init; }
    public int? Size { get; init; }
}
