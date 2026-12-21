using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed partial class PdfResource
{
    private async Task<PdfDocumentResult> Document(string[] route, object? query, HttpContent body,
        ProcessingOptions? processing, CancellationToken ct)
    {
        using (body)
        {
            var url = await Url(route, query, ct).ConfigureAwait(false);
            var result = await Http.RequestMediaAsync<PdfDocumentResult>(HttpMethod.Post, url, body,
                timeoutMs: ImazeoVersion.PdfTimeoutMs, headers: processing?.Headers(), cancellationToken: ct)
                .ConfigureAwait(false);
            if (result is BinaryResult file)
                return new PdfDocumentResult { Data = file.Data, RequestId = file.RequestId };

            var preview = (JsonSuccess<PdfDocumentResult>)result;
            preview.Data.RequestId = preview.Meta.RequestId;
            return preview.Data;
        }
    }

    private Task<PdfDocumentResult> Edit(string action, UploadSource source, object query,
        ProcessingOptions? processing, CancellationToken ct, object? fields = null, UploadSource? image = null)
    {
        var form = Files([source], "document.pdf");
        if (fields is not null)
        {
            foreach (var field in JsonSerializer.SerializeToElement(fields, HttpTransport.JsonOptions).EnumerateObject())
            {
                var value = field.Value;
                var content = value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
                form.Add(new StringContent(content), field.Name);
            }
        }
        if (image is not null)
            MultipartHelper.AppendFile(form, "image", MultipartHelper.PrepareUpload(image, "watermark.png", "image/png"));
        return Document(Route(action), query, form, processing, ct);
    }

    public Task<PdfDocumentResult> MetadataAsync(UploadSource source, PdfMetadata metadata,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("metadata", source, new { preview }, processing, cancellationToken, metadata);

    public Task<PdfDocumentResult> FormFieldsAsync(UploadSource source, IEnumerable<PdfFormChange> values,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("form-fields", source, new { preview }, processing, cancellationToken, new { values });

    public Task<PdfDocumentResult> OcrAsync(UploadSource source, string? language = null,
        string? recognitionQuality = null, string? ranges = null, bool? preview = null,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("ocr", source, new { preview, language, recognitionQuality, ranges }, processing, cancellationToken);

    public Task<PdfDocumentResult> PdfAAsync(UploadSource source, int? part = null,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("pdfa", source, new { preview, part }, processing, cancellationToken);

    public Task<PdfDocumentResult> FlattenAsync(UploadSource source, string? target = null,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("flatten", source, new { preview, target }, processing, cancellationToken);

    public Task<PdfDocumentResult> RepairAsync(UploadSource source, bool? preview = null,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("repair", source, new { preview }, processing, cancellationToken);

    public Task<PdfDocumentResult> WatermarkAsync(UploadSource source, PdfWatermark watermark,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        var text = watermark as PdfTextWatermark;
        var image = watermark as PdfImageWatermark;
        var query = new
        {
            preview, type = text is null ? "image" : "text", watermark.Position, watermark.Ranges,
            watermark.Opacity, watermark.Rotation, size = image?.Size, font = text?.Font,
            fontSize = text?.FontSize, color = text?.Color
        };
        return Edit("watermark", source, query, processing, cancellationToken,
            new { text = text?.Text }, image?.Image);
    }

    public Task<PdfDocumentResult> PageNumbersAsync(UploadSource source, PdfPageNumbersOptions? options = null,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        options ??= new();
        return Edit("page-numbers", source, new
        {
            preview, options.Position, options.NumberFormat, options.StartNumber,
            options.Font, options.FontSize, options.Color, options.Ranges
        }, processing, cancellationToken);
    }

    public Task<PdfDocumentResult> RedactAsync(UploadSource source, IEnumerable<PdfRedactionBox> boxes,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Edit("redact", source, new { preview }, processing, cancellationToken, new { boxes });

    public Task<PdfDocumentResult> CropAsync(UploadSource source, PdfBox box, string? ranges = null,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        var cropBox = FormattableString.Invariant($"{box.Left},{box.Top},{box.Right},{box.Bottom}");
        return Edit("crop", source, new { preview, cropBox, ranges }, processing, cancellationToken);
    }

    public Task<PdfDocumentResult> ResizeAsync(UploadSource source, PdfResizeOptions options,
        bool? preview = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        if (options.PageSize == "custom"
            ? options.WidthMm is null || options.HeightMm is null || options.Orientation is not null
            : options.WidthMm is not null || options.HeightMm is not null)
            throw new ArgumentException("Specify width and height only for custom sizes, and orientation only for standard sizes.", nameof(options));

        return Edit("resize", source, new
        {
            preview, options.PageSize, options.Orientation, options.WidthMm, options.HeightMm,
            options.Scaling, options.Ranges
        }, processing, cancellationToken);
    }
}
