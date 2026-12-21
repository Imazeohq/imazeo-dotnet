using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed partial class PdfResource : ProjectResource
{
    internal PdfResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
        : base(http, projectId) { }

    private static string[] Route(string action) => ["tools", "pdf", .. action.Split('/')];

    private static MultipartFormDataContent Files(IEnumerable<UploadSource> sources, string? filename = null)
    {
        var form = new MultipartFormDataContent();
        int count = 0;
        foreach (var source in sources)
        {
            count++;
            var name = filename ?? $"file-{count}.pdf";
            MultipartHelper.AppendFile(form, "file", MultipartHelper.PrepareUpload(source, name, "application/pdf"));
        }
        if (count == 0) throw new ArgumentException("At least one PDF is required.", nameof(sources));
        return form;
    }

    private async Task<T> Read<T>(string action, UploadSource source, object? query,
        ProcessingOptions? processing, CancellationToken ct)
    {
        using var form = Files([source], "document.pdf");
        var url = await Url(Route(action), query, ct).ConfigureAwait(false);
        var result = await Http.RequestMultipartJsonAsync<T>(HttpMethod.Post, url, form,
            timeoutMs: ImazeoVersion.PdfTimeoutMs, headers: processing?.Headers(), cancellationToken: ct)
            .ConfigureAwait(false);
        return result.Data;
    }

    private async Task<BinaryResult> Download(string action, IEnumerable<UploadSource> sources, object? query,
        ProcessingOptions? processing, CancellationToken ct, string? password = null, string? filename = null)
    {
        using var form = Files(sources, filename);
        if (password is not null) form.Add(new StringContent(password), "password");
        var url = await Url(Route(action), query, ct).ConfigureAwait(false);
        var result = await Http.RequestMediaAsync<JsonElement>(HttpMethod.Post, url, form,
            timeoutMs: ImazeoVersion.PdfTimeoutMs, headers: processing?.Headers(), cancellationToken: ct)
            .ConfigureAwait(false);
        return result as BinaryResult ?? throw new InvalidOperationException($"Expected binary output from {action}.");
    }

    public Task<PdfInfo> InfoAsync(byte[] data, string? filename = null, CancellationToken cancellationToken = default)
        => InfoAsync(data, filename, cancellationToken, null);

    public Task<PdfInfo> InfoAsync(byte[] data, string? filename, CancellationToken cancellationToken, ProcessingOptions? processing)
        => InfoAsync(new UploadSource { Data = data, Filename = filename }, cancellationToken, processing);

    public Task<PdfInfo> InfoAsync(UploadSource source, CancellationToken cancellationToken = default)
        => InfoAsync(source, cancellationToken, null);

    public Task<PdfInfo> InfoAsync(UploadSource source, CancellationToken cancellationToken, ProcessingOptions? processing)
        => Read<PdfInfo>("info", source, null, processing, cancellationToken);

    public Task<object> RenderAsync(byte[] data, PdfRenderOptions? options = null, CancellationToken cancellationToken = default)
        => RenderAsync(data, options, cancellationToken, null);

    public Task<object> RenderAsync(byte[] data, PdfRenderOptions? options, CancellationToken cancellationToken, ProcessingOptions? processing)
        => RenderAsync(new UploadSource { Data = data, Filename = options?.Filename }, options, cancellationToken, processing);

    /// <summary>Returns BinaryResult for one page or PdfMultiPageRenderResult for several pages.</summary>
    public Task<object> RenderAsync(UploadSource source, PdfRenderOptions? options = null, CancellationToken cancellationToken = default)
        => RenderAsync(source, options, cancellationToken, null);

    private sealed record RenderResponse(IReadOnlyList<PdfRenderPage> Pages);

    public async Task<object> RenderAsync(UploadSource source, PdfRenderOptions? options,
        CancellationToken cancellationToken, ProcessingOptions? processing)
    {
        options ??= new PdfRenderOptions();
        using var form = Files([source], options.Filename ?? "document.pdf");
        var query = new { options.Pages, options.RangeStart, options.RangeEnd, options.All, options.Format, options.Scale, options.Quality };
        var url = await Url(Route("render"), query, cancellationToken).ConfigureAwait(false);
        var result = await Http.RequestMediaAsync<RenderResponse>(HttpMethod.Post, url, form,
            timeoutMs: ImazeoVersion.PdfTimeoutMs, headers: processing?.Headers(), cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return result is JsonSuccess<RenderResponse> json
            ? new PdfMultiPageRenderResult { Pages = json.Data.Pages, RequestId = json.Meta.RequestId }
            : result;
    }

    public Task<BinaryResult> MergeAsync(IEnumerable<UploadSource> sources, CancellationToken cancellationToken = default)
        => MergeAsync(sources, cancellationToken, null);

    public Task<BinaryResult> MergeAsync(IEnumerable<UploadSource> sources, CancellationToken cancellationToken, ProcessingOptions? processing)
        => Download("merge", sources, null, processing, cancellationToken);

    public Task<BinaryResult> ExtractAsync(byte[] data, PdfExtractOptions options, CancellationToken cancellationToken = default)
        => ExtractAsync(data, options, cancellationToken, null);

    public Task<BinaryResult> ExtractAsync(byte[] data, PdfExtractOptions options, CancellationToken cancellationToken, ProcessingOptions? processing)
        => ExtractAsync(new UploadSource { Data = data, Filename = options.Filename }, options, cancellationToken, processing);

    public Task<BinaryResult> ExtractAsync(UploadSource source, PdfExtractOptions options, CancellationToken cancellationToken = default)
        => ExtractAsync(source, options, cancellationToken, null);

    public Task<BinaryResult> ExtractAsync(UploadSource source, PdfExtractOptions options, CancellationToken cancellationToken, ProcessingOptions? processing)
        => Download("extract", [source], new { options.Pages, options.RangeStart, options.RangeEnd },
            processing, cancellationToken, filename: options.Filename ?? "document.pdf");

    public Task<PdfMetadataSource> MetadataSourceAsync(UploadSource source, CancellationToken cancellationToken = default)
        => Read<PdfMetadataSource>("metadata/source", source, null, null, cancellationToken);

    public Task<PdfFormSource> FormFieldsSourceAsync(UploadSource source, CancellationToken cancellationToken = default)
        => Read<PdfFormSource>("form-fields/source", source, null, null, cancellationToken);

    public Task<PdfThumbnails> ThumbnailsAsync(UploadSource source, CancellationToken cancellationToken = default)
        => Read<PdfThumbnails>("organize/thumbnails", source, null, null, cancellationToken);

    public Task<PdfPageSource> CropSourceAsync(UploadSource source, int? page = null, CancellationToken cancellationToken = default)
        => Read<PdfPageSource>("crop/source", source, new { page }, null, cancellationToken);

    public Task<PdfPageSource> RedactSourceAsync(UploadSource source, int? page = null, CancellationToken cancellationToken = default)
        => Read<PdfPageSource>("redact/source", source, new { page }, null, cancellationToken);

    public Task<BinaryResult> TextAsync(UploadSource source, string? ranges = null,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Download("text", [source], new { ranges }, processing, cancellationToken);

    public Task<PdfImages> ImagesAsync(UploadSource source, string? ranges = null,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Read<PdfImages>("images", source, new { ranges }, processing, cancellationToken);

    /// <summary>Split into individual pages, or specify ranges to group pages into parts.</summary>
    public Task<PdfSplit> SplitAsync(UploadSource source, string? ranges = null,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Read<PdfSplit>("split", source, new { splitMode = ranges is null ? "pages" : "ranges", ranges },
            processing, cancellationToken);

    public Task<BinaryResult> OrganizeAsync(IEnumerable<UploadSource> sources, IEnumerable<PdfPageEdit> pages,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
    {
        var files = sources.ToList();
        if (files.Count is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(sources));
        var layout = string.Join(",", pages.Select(p =>
        {
            if (p.Page < 1 || p.Source < 1 || p.Source > files.Count || p.Rotation is not (0 or 90 or 180 or 270))
                throw new ArgumentException("Check the source, page and rotation.", nameof(pages));
            return (p.Source == 1 ? "" : $"{p.Source}/") + $"{p.Page}:{p.Rotation}";
        }));
        ArgumentException.ThrowIfNullOrEmpty(layout);
        return Download("organize", files, new { layout }, processing, cancellationToken);
    }

    public Task<BinaryResult> CompressAsync(UploadSource source, string? level = null,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Download("compress", [source], new { level }, processing, cancellationToken);

    public Task<BinaryResult> ProtectAsync(UploadSource source, string password,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Download("protect", [source], null, processing, cancellationToken, password);

    public Task<BinaryResult> UnlockAsync(UploadSource source, string password,
        ProcessingOptions? processing = null, CancellationToken cancellationToken = default)
        => Download("unlock", [source], null, processing, cancellationToken, password);
}
