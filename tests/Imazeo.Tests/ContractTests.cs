using System.Net.Http.Json;
using System.Text.Json;
using Imazeo.Models;
using Xunit;

namespace Imazeo.Tests;

public class ContractTests
{
    private const string Id = "e778c370-e340-4437-bf88-007dbd382012";
    private const string Project = "63dfe60c-fb2a-4133-a86f-60868be25679";
    private const string Site = "https://imazeo.com/";
    private static readonly JsonElement Contract = JsonSerializer.Deserialize<JsonElement>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "openapi", "backend.json")));

    [Theory]
    [InlineData(typeof(QuoteKinds), "CreditQuoteInputDto")]
    [InlineData(typeof(ArtifactKinds), "ToolArtifactResponseDto")]
    public void Constants_match_every_kind(Type constants, string name)
    {
        var values = Contract.GetProperty("components").GetProperty("schemas").GetProperty(name)
            .GetProperty("properties").GetProperty("kind").GetProperty("enum");
        Assert.Equal(values.EnumerateArray().Select(v => v.GetString()).Order(),
            constants.GetFields().Select(f => (string?)f.GetRawConstantValue()).Order());
    }

    private sealed class ContractHandler : HttpMessageHandler
    {
        public readonly HashSet<string> Seen = [];
        public object? Data { get; set; } = new { };
        public Dictionary<string, string> Fields { get; } = [];
        public List<byte[]> Files { get; } = [];
        public Dictionary<string, string> Query { get; private set; } = [];
        public ProcessingOptions? ExpectedProcessing { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("sdk-test", request.Headers.GetValues("X-API-Key").Single());
            Assert.Null(request.Headers.Authorization);
            var uri = request.RequestUri!;
            Assert.Equal("api.imazeo.com", uri.Host);
            var path = uri.AbsolutePath.Replace(Project, "{projectId}").Replace(Id, "{id}");
            var method = request.Method.Method.ToLowerInvariant();
            var operation = Contract.GetProperty("paths").GetProperty(path).GetProperty(method);
            Seen.Add(method + " " + path);

            Query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Split('=', 2)).ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
            var parameters = operation.TryGetProperty("parameters", out var list) ? list.EnumerateArray().ToArray() : [];
            var allowed = parameters.Where(p => p.GetProperty("in").GetString() == "query")
                .Select(p => p.GetProperty("name").GetString()).ToArray();
            Assert.Empty(Query.Keys.Except(allowed));
            foreach (var parameter in parameters.Where(p => p.TryGetProperty("required", out var r) && r.GetBoolean()))
            {
                var key = parameter.GetProperty("name").GetString()!;
                if (parameter.GetProperty("in").GetString() == "header") Assert.True(request.Headers.Contains(key), key);
                if (parameter.GetProperty("in").GetString() == "query") Assert.True(Query.ContainsKey(key), key);
            }
            if (ExpectedProcessing != null)
            {
                Assert.Equal(ExpectedProcessing.QuoteId, request.Headers.GetValues("X-Quote-ID").Single());
                Assert.Equal(ExpectedProcessing.IdempotencyKey, request.Headers.GetValues("Idempotency-Key").Single());
            }

            Fields.Clear();
            Files.Clear();
            if (operation.TryGetProperty("requestBody", out var body))
            {
                var content = request.Content!;
                var schema = body.GetProperty("content").GetProperty(content.Headers.ContentType!.MediaType!).GetProperty("schema");
                if (content is MultipartFormDataContent form)
                {
                    foreach (var part in form)
                    {
                        var name = part.Headers.ContentDisposition!.Name!.Trim('"');
                        if (name == "file") Files.Add(await part.ReadAsByteArrayAsync(ct));
                        Fields[name] = await part.ReadAsStringAsync(ct);
                    }
                }
                else
                {
                    var name = schema.GetProperty("$ref").GetString()!.Split('/').Last();
                    schema = Contract.GetProperty("components").GetProperty("schemas").GetProperty(name);
                    var json = await content.ReadFromJsonAsync<JsonElement>(ct);
                    foreach (var field in json.EnumerateObject()) Fields[field.Name] = field.Value.ToString();
                }
                foreach (var field in Fields.Keys) Assert.True(schema.GetProperty("properties").TryGetProperty(field, out _), field);
                if (schema.TryGetProperty("required", out var required))
                    foreach (var field in required.EnumerateArray()) Assert.Contains(field.GetString()!, Fields.Keys);
            }

            var response = new HttpResponseMessage();
            response.Headers.Add("X-Request-ID", "req-1");
            if (Data is null)
            {
                response.Content = new ByteArrayContent([1, 2, 3]);
                response.Content.Headers.ContentType = new("application/pdf");
            }
            else
            {
                response.Content = JsonContent.Create(new { success = true, data = Data, meta = new { requestId = "req-1" } });
            }
            return response;
        }
    }

    private static ImazeoClient Client(ContractHandler handler) => new(new ImazeoOptions
    {
        ApiKey = "sdk-test", ProjectId = Project, HttpMessageHandler = handler
    });

    private static readonly ProcessingOptions Processing = new()
    {
        QuoteId = Id, IdempotencyKey = Guid.NewGuid().ToString()
    };

    [Fact]
    public async Task Every_project_operation_matches_the_reviewed_contract()
    {
        var handler = new ContractHandler();
        using var client = Client(handler);
        UploadSource file = new byte[] { 1, 2 };
        var key = Processing.IdempotencyKey!;
        await client.Context.GetAsync();
        await client.Credits.QuoteAsync(new() { Kind = QuoteKinds.PdfInfo, Units = 1 });
        await client.Operations.GetAsync(Id);
        await client.Operations.LookupAsync(new() { Kind = QuoteKinds.PdfInfo, Key = key });
        Assert.IsType<JsonElement>(await client.Operations.ResultAsync(Id));
        await client.Images.UploadAsync(file);
        await client.Images.GetAsync(Id);
        await client.Images.DeleteAsync(Id);
        await client.Transforms.GetAsync(Id);
        await client.Transforms.DeleteAsync(Id);
        await client.Outputs.SummaryWithScopeAsync("generated");
        await client.Artifacts.GetAsync(Id);
        await client.Artifacts.DeleteAsync(Id);
        await client.Artifacts.SaveAsync(file, new()
        {
            ContentType = "application/pdf", Kind = ArtifactKinds.PdfProtect, DisplayName = "Protected.pdf",
            Password = key
        });
        Assert.Equal(file.Data, Assert.Single(handler.Files));
        Assert.Equal(key, handler.Fields["password"]);
        Assert.DoesNotContain("requestSnapshot", handler.Fields.Keys);
        await client.DynamicCodes.CapabilitiesAsync();
        await client.DynamicCodes.GetAsync(Id);
        await client.DynamicCodes.CreateAsync(new() { Name = "Docs", Destination = Site }, key);
        await client.DynamicCodes.UpdateAsync(Id, new() { ExpectedRevision = 1, Name = "API docs" }, Guid.NewGuid().ToString());
        await client.DynamicCodes.AnalyticsAsync(Id);
        await client.Conversions.CapabilitiesAsync();
        await client.Conversions.LookupAsync(key);
        await client.Conversions.GetAsync(Id);
        await client.Conversions.SaveAsync(Id);
        await client.Conversions.CancelAsync(Id);
        handler.ExpectedProcessing = Processing;
        await client.Conversions.DOCXAsync(file, Processing);
        await client.Conversions.PPTXAsync(file, Processing);
        await client.Conversions.XLSXAsync(file, Processing);
        await client.Conversions.WebsiteAsync(Site, Processing);
        handler.ExpectedProcessing = null;

        handler.Data = Array.Empty<object>();
        await client.Images.ListAsync();
        await client.Transforms.ListAsync();
        await client.Outputs.ListAsync();
        await client.DynamicCodes.ListAsync();
        await client.Artifacts.ListAsync();
        await client.Conversions.ListAsync();

        handler.Data = null;
        await client.Images.DownloadAsync(Id);
        await client.Transforms.DownloadAsync(Id);
        await client.Artifacts.DownloadAsync(Id);
        await client.DynamicCodes.ExportAnalyticsAsync(Id);
        await client.Conversions.DownloadAsync(Id);
        Assert.IsType<BinaryResult>(await client.Operations.ResultAsync(Id));
        handler.ExpectedProcessing = Processing;
        await client.Transforms.CreateAsync(new() { ImageId = Id, Transform = new() { Width = 400 } }, default, Processing);
        await client.Qr.GenerateAsync(new() { Content = Site }, default, Processing);
        await client.Barcodes.GenerateAsync(new() { Type = BarcodeTypes.Code128, Content = "IMZ-128" }, default, Processing);
        await client.Conversions.CaptureHtmlAsync(new() { Html = "<h1>Inventory</h1>", Format = "png" }, Processing);
        await CheckPdfAsync(client, handler, file);

        var expected = Contract.GetProperty("paths").EnumerateObject().SelectMany(path =>
            path.Value.EnumerateObject().Select(op => op.Name + " " + path.Name));
        Assert.Equal(expected.Order(), handler.Seen.Order());
    }

    private static async Task CheckPdfAsync(ImazeoClient client, ContractHandler h, UploadSource file)
    {
        var pdf = client.Pdf;
        var p = Processing;
        h.ExpectedProcessing = null;
        h.Data = new { signed = true, encrypted = false, title = "Report" };
        Assert.True((await pdf.MetadataSourceAsync(file)).Signed);
        h.Data = new { fields = new[] { new { name = "Active", type = "checkbox", value = false, editable = true } } };
        Assert.False((await pdf.FormFieldsSourceAsync(file)).Fields.Single().Value.GetBoolean());
        h.Data = new { maxPages = 2, thumbnails = new string?[] { "AQI=", null } };
        Assert.Null((await pdf.ThumbnailsAsync(file)).Thumbnails[1]);
        h.Data = new { pageCount = 2, pageNumber = 2, png = "AQI=" };
        Assert.Equal(2, (await pdf.CropSourceAsync(file, 2)).PageNumber);
        Assert.Equal(file.Data, (await pdf.RedactSourceAsync(file, 2)).Png);

        h.ExpectedProcessing = p;
        h.Data = new { pageCount = 1, pages = new[] { new { rotation = 90 } }, details = new { tagged = true } };
        var info = await pdf.InfoAsync(file, default, p);
        Assert.True(info.Details!.Tagged);
        Assert.Equal(90, info.Pages.Single().Rotation);
        h.Data = new { images = new[] { new { page = 1, width = 24, height = 24, png = "AQI=" } } };
        Assert.Equal(file.Data, (await pdf.ImagesAsync(file, "1", p)).Images.Single().Png);
        h.Data = new { parts = new[] { new { start = 1, end = 2, pdf = "AQI=" } } };
        Assert.Equal(file.Data, (await pdf.SplitAsync(file, "1-2", p)).Parts.Single().Pdf);
        Assert.Equal("ranges", h.Query["splitMode"]);
        await pdf.SplitAsync(file, processing: p);
        Assert.Equal("pages", h.Query["splitMode"]);
        Assert.DoesNotContain("ranges", h.Query.Keys);

        h.Data = null;
        await pdf.TextAsync(file, "1", p);
        await pdf.RenderAsync(file, new() { Pages = "1", Scale = 1.5 }, default, p);
        Assert.Equal("1.5", h.Query["scale"]);
        await pdf.MergeAsync([file, file], default, p);
        await pdf.ExtractAsync(file, new() { Pages = "1" }, default, p);
        await pdf.CompressAsync(file, "balanced", p);
        await pdf.OrganizeAsync([file, new byte[] { 3 }], [new(3), new(1, 90, 2)], p);
        Assert.Equal("3:0,2/1:90", h.Query["layout"]);
        Assert.Equal(new byte[] { 3 }, h.Files[1]);
        await pdf.ProtectAsync(file, p.IdempotencyKey!, p);
        Assert.Equal(p.IdempotencyKey, h.Fields["password"]);
        await pdf.UnlockAsync(file, p.IdempotencyKey!, p);
        Assert.Equal(p.IdempotencyKey, h.Fields["password"]);

        await pdf.MetadataAsync(file, new(Title: "", Keywords: "Q4"), processing: p);
        Assert.Equal("", h.Fields["title"]);
        Assert.DoesNotContain("author", h.Fields.Keys);
        await pdf.FormFieldsAsync(file, [new("Plan", null), new("Active", false)], processing: p);
        Assert.Equal("[{\"name\":\"Plan\",\"value\":null},{\"name\":\"Active\",\"value\":false}]", h.Fields["values"]);
        await pdf.OcrAsync(file, "eng", "high", "1", processing: p);
        await pdf.PdfAAsync(file, 2, processing: p);
        await pdf.FlattenAsync(file, "forms", processing: p);
        await pdf.RepairAsync(file, processing: p);
        await pdf.WatermarkAsync(file, new PdfTextWatermark { Text = "Issued", Opacity = 50 }, processing: p);
        Assert.Equal("Issued", h.Fields["text"]);
        await pdf.WatermarkAsync(file, new PdfImageWatermark { Image = file }, processing: p);
        Assert.Contains("image", h.Fields.Keys);
        Assert.DoesNotContain("text", h.Fields.Keys);
        await pdf.CropAsync(file, new(10, 20, 900, 950), processing: p);
        Assert.Equal("10,20,900,950", h.Query["cropBox"]);
        await pdf.RedactAsync(file, [new(1, 10, 20, 900, 950)], processing: p);
        Assert.Contains("\"page\":1", h.Fields["boxes"]);
        var resized = await pdf.ResizeAsync(file, new("custom", WidthMm: 150, HeightMm: 200), processing: p);
        Assert.Null(resized.FirstPage);
        Assert.Equal(new byte[] { 1, 2, 3 }, resized.Data);
        Assert.Equal("req-1", resized.RequestId);

        h.Data = new { pdf = "AQI=", firstPage = "Aw==", pageCount = 3, previewPageNumber = 2 };
        var result = await pdf.PageNumbersAsync(file, new(Ranges: "2-3"), true, p);
        Assert.Equal("true", h.Query["preview"]);
        Assert.Equal(file.Data, result.Data);
        Assert.Equal(new byte[] { 3 }, result.FirstPage);
        Assert.Equal(2, result.PreviewPageNumber);
        Assert.Equal("req-1", result.RequestId);
        var layout = new PdfLayout { PaperSize = "Letter", Preview = true, Password = p.IdempotencyKey };
        await pdf.DocxToPdfAsync(file, new() { RenderHeaders = false }, layout, p);
        Assert.Equal("false", h.Query["renderHeaders"]);
        await pdf.XlsxToPdfAsync(file, new() { PaperSize = "A4" }, layout, p);
        Assert.Equal("A4", h.Query["paperSize"]);
        var options = JsonSerializer.Deserialize<JsonElement>(h.Fields["pdf"]);
        Assert.Equal("Letter", options.GetProperty("paperSize").GetString());
        Assert.Equal(p.IdempotencyKey, options.GetProperty("password").GetString());
        await pdf.PptxToPdfAsync(file, new() { Page = 1 }, layout, p);
        await pdf.HtmlToPdfAsync(new() { Html = "<h1>Inventory</h1>", Preview = true }, p);
        await pdf.WebsiteToPdfAsync(new() { Url = Site, Preview = true, Capture = new() { Mode = "viewport" } }, p);
        Assert.Equal("{\"mode\":\"viewport\"}", h.Fields["capture"]);
        await pdf.ImageToPdfAsync(new() { ImageId = Id, Preview = true, Transform = new() { Width = 200 } }, p);
        Assert.Equal("{\"width\":200}", h.Fields["transform"]);
    }

    [Fact]
    public async Task Render_scale_is_invariant_and_multi_page_results_retain_base64()
    {
        var handler = new ContractHandler
        {
            Data = new { pages = new[] { new { pageNumber = 1, data = "AQI=" }, new { pageNumber = 2, data = "Aw==" } } }
        };
        using var client = Client(handler);
        System.Globalization.CultureInfo.CurrentCulture = new("fr-FR");
        var response = await client.Pdf.RenderAsync(new byte[] { 1 }, new() { Pages = "1,2", Scale = 1.5 });
        Assert.Equal("1.5", handler.Query["scale"]);
        var pages = Assert.IsType<PdfMultiPageRenderResult>(response);
        Assert.Equal("Aw==", pages.Pages[1].Data);
        Assert.Equal("req-1", pages.RequestId);
    }

    private sealed class DelayedContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context)
            => throw new InvalidOperationException("The response read requires a cancellation token.");

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context,
            CancellationToken cancellationToken) => Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class SlowHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            => Task.FromResult(new HttpResponseMessage { Content = new DelayedContent() });
    }

    [Fact]
    public async Task Timeout_covers_response_body_and_preserves_caller_cancellation()
    {
        using var client = new ImazeoClient(new ImazeoOptions
        {
            ApiKey = "sdk-test", ProjectId = Project, HttpMessageHandler = new SlowHandler(), TimeoutMs = 100
        });
        var error = await Assert.ThrowsAsync<Errors.NetworkError>(() => client.Images.GetAsync(Id));
        Assert.Contains("timed out", error.Message);
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Images.GetAsync(Id, stop.Token));
    }

    [Fact]
    public async Task Invalid_combinations_fail_before_sending_any_request()
    {
        var handler = new ContractHandler();
        using var client = Client(handler);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Pdf.ImageToPdfAsync(new() { ImageId = Id, Url = Site }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Pdf.ImageToPdfAsync(new() { ImageId = Id, Transform = new() { Quality = 90 } }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Pdf.ResizeAsync(new byte[] { 1 }, new("custom")));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Images.GetAsync(".."));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.Conversions.WebsiteAsync(Site,
            new ProcessingOptions { IdempotencyKey = Guid.NewGuid().ToString() }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Artifacts.SaveAsync(new byte[] { 1 }, new()
        {
            Kind = ArtifactKinds.PdfProtect, ContentType = "application/pdf", DisplayName = "Protected.pdf"
        }));
        Assert.Empty(handler.Seen);
    }
}
