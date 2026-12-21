using System.Text;
using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed class ConversionsResource : ProjectResource
{
    internal ConversionsResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
        : base(http, projectId) { }

    public Task<ConversionCapabilities> CapabilitiesAsync(CancellationToken cancellationToken = default)
        => Json<ConversionCapabilities>(HttpMethod.Get, ["conversions", "capabilities"], ct: cancellationToken);

    public Task<ConversionJob> GetAsync(string id, CancellationToken cancellationToken = default)
        => Json<ConversionJob>(HttpMethod.Get, ["conversions", id], ct: cancellationToken);

    public Task<ConversionJob> CancelAsync(string id, CancellationToken cancellationToken = default)
        => Json<ConversionJob>(HttpMethod.Post, ["conversions", id, "cancel"], ct: cancellationToken);

    public Task<ToolArtifact> SaveAsync(string id, CancellationToken cancellationToken = default)
        => Json<ToolArtifact>(HttpMethod.Post, ["conversions", id, "save"], ct: cancellationToken);

    public Task<BinaryResult> DownloadAsync(string id, CancellationToken cancellationToken = default)
        => Binary(["conversions", id, "download"], null, cancellationToken);

    public Task<List<ConversionJob>> ListAsync(string engine = "docx", CancellationToken cancellationToken = default)
        => Json<List<ConversionJob>>(HttpMethod.Get, ["conversions"], query: new { engine }, ct: cancellationToken);

    public Task<ConversionJob> LookupAsync(string key, CancellationToken cancellationToken = default)
        => Json<ConversionJob>(HttpMethod.Get, ["conversions", "lookup"], query: new { key }, ct: cancellationToken);

    /// <summary>Render supplied HTML and CSS directly to an image.</summary>
    public async Task<BinaryResult> CaptureHtmlAsync(HtmlCaptureInput input,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        var url = await Url(["tools", "html", "capture"], null, cancellationToken).ConfigureAwait(false);
        using var body = new StringContent(JsonSerializer.Serialize(input, HttpTransport.JsonOptions),
            Encoding.UTF8, "application/json");
        return await Http.RequestBinaryAsync(HttpMethod.Post, url, body, processing?.Headers(),
            ImazeoVersion.PdfTimeoutMs, cancellationToken).ConfigureAwait(false);
    }

    private static void RequireJobHeaders(ProcessingOptions request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.QuoteId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.IdempotencyKey);
    }

    public Task<ConversionJob> WebsiteAsync(string url, ProcessingOptions request,
        WebsiteOptions? options = null, CancellationToken cancellationToken = default)
    {
        RequireJobHeaders(request);
        return Json<ConversionJob>(HttpMethod.Post, ["conversions", "website"], new { url },
            options, request, cancellationToken);
    }

    private async Task<ConversionJob> Upload(string engine, UploadSource source, ProcessingOptions request,
        object? options, CancellationToken ct)
    {
        RequireJobHeaders(request);
        using var form = new MultipartFormDataContent();
        var prepared = MultipartHelper.PrepareUpload(source, "document." + engine, "application/octet-stream");
        MultipartHelper.AppendFile(form, "file", prepared);
        var url = await Url(["conversions", engine], options, ct).ConfigureAwait(false);
        var result = await Http.RequestMultipartJsonAsync<ConversionJob>(HttpMethod.Post, url, form,
            uploadLength: source.Data.Length, headers: request.Headers(), cancellationToken: ct).ConfigureAwait(false);
        return result.Data;
    }

    public Task<ConversionJob> DOCXAsync(UploadSource source, ProcessingOptions request,
        DocxOptions? options = null, CancellationToken cancellationToken = default)
        => Upload("docx", source, request, options, cancellationToken);

    public Task<ConversionJob> XLSXAsync(UploadSource source, ProcessingOptions request,
        XlsxOptions? options = null, CancellationToken cancellationToken = default)
        => Upload("xlsx", source, request, options, cancellationToken);

    public Task<ConversionJob> PPTXAsync(UploadSource source, ProcessingOptions request,
        PptxOptions? options = null, CancellationToken cancellationToken = default)
        => Upload("pptx", source, request, options, cancellationToken);
}
