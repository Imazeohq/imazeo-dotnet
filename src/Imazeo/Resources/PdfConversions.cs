using System.Text;
using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed partial class PdfResource
{
    private static StringContent JsonBody(object input)
        => new(JsonSerializer.Serialize(input, HttpTransport.JsonOptions), Encoding.UTF8, "application/json");

    public Task<PdfDocumentResult> HtmlToPdfAsync(HtmlPdfInput input,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Document(Route("html-to-pdf"), null, JsonBody(input), processing, cancellationToken);

    public Task<PdfDocumentResult> WebsiteToPdfAsync(WebsitePdfInput input,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Document(Route("website-to-pdf"), null, JsonBody(input), processing, cancellationToken);

    public Task<PdfDocumentResult> ImageToPdfAsync(ImagePdfInput input,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        if ((input.ImageId is null) == (input.Url is null))
            throw new ArgumentException("Specify exactly one image ID or URL.", nameof(input));
        if (input.Transform?.Format is not null || input.Transform?.Quality is not null)
            throw new ArgumentException("Image-to-PDF does not accept format or quality.", nameof(input));
        return Document(["transforms", "pdf"], null, JsonBody(input), processing, cancellationToken);
    }

    private Task<PdfDocumentResult> Office(string engine, UploadSource source, object? options,
        PdfLayout? pdf, ProcessingOptions? processing, CancellationToken ct)
    {
        var form = new MultipartFormDataContent();
        if (pdf is not null)
            form.Add(new StringContent(JsonSerializer.Serialize<PdfLayout>(pdf, HttpTransport.JsonOptions)), "pdf");
        MultipartHelper.AppendFile(form, "file",
            MultipartHelper.PrepareUpload(source, "document." + engine, "application/octet-stream"));
        return Document(Route(engine + "-to-pdf"), options, form, processing, ct);
    }

    public Task<PdfDocumentResult> DocxToPdfAsync(UploadSource source, DocxPdfOptions? options = null,
        PdfLayout? pdf = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Office("docx", source, options, pdf, processing, cancellationToken);

    public Task<PdfDocumentResult> XlsxToPdfAsync(UploadSource source, XlsxPdfOptions? options = null,
        PdfLayout? pdf = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Office("xlsx", source, options, pdf, processing, cancellationToken);

    public Task<PdfDocumentResult> PptxToPdfAsync(UploadSource source, PptxPdfOptions? options = null,
        PdfLayout? pdf = null, ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Office("pptx", source, options, pdf, processing, cancellationToken);
}
