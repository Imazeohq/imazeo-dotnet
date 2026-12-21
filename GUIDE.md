# Imazeo .NET SDK guide

This guide describes the SDK in the same source tree or NuGet archive. For an installed package, select the matching Git tag. See [the quickstart](README.md) for installation and [the API reference](https://imazeo.com/docs/api-reference/) for endpoint limits and permissions.

## Run a complete workflow

From the repository root, provide `IMAZEO_API_KEY` through the environment. These commands call the API and can use project credits. Run them in a directory without the listed outputs. Each program opens new output files exclusively.

| Command | Input and result |
| --- | --- |
| `dotnet run --project examples/QrExample` | Write `qr.png` linking to the Imazeo docs. |
| `dotnet run --project examples/UploadTransform -- photo.jpg` | Supply a JPEG, PNG or WebP file. The original remains in the project. The ephemeral transform writes `out.webp`. |
| `dotnet run --project examples/PdfPages -- delivery-note.pdf` | Use the [two-page delivery note](https://imazeo.com/examples/assets/delivery-note.pdf) or a PDF of your own. Write `numbered.pdf` and, when available, `preview.png`. |
| `dotnet run --project examples/HtmlReport` | Render an embedded HTML table and CSS into `inventory.pdf`. |

## Authentication and transport

Use one long-lived `ImazeoClient` per project key on a trusted server. The client sends `X-API-Key`. Specify `ProjectId` only when you already know the project for that key. Otherwise the client resolves it on the first project request. `Context.GetAsync()` returns `ProjectId` and `KeyId`.

- `ImazeoClient.Version` identifies the SDK. `ImazeoClient.ApiCompatibility` identifies the supported API version, `v1`.
- The default timeout is 60 seconds. Context, QR and barcode requests use 30 seconds. PDF operations and direct HTML capture use 120 seconds. Pass a `CancellationToken` to set a shorter deadline.
- The built-in transport disables redirects. For an injected `HttpClient` or `HttpMessageHandler`, disable redirects to prevent forwarding a project key. A shared client retains its own timeout and lifetime. The SDK disposes a handler supplied on its own.
- Files and responses are buffered. Use `UploadSource` to supply bytes with a filename and media type. The SDK handles multipart boundaries and upload length headers where required.

## Quotes and recovery

Request one unit per operation, except for `pdf.render` where units equal the selected page count. Set `Remote = true` for URL input to `image.transform` or `image.to-pdf`. Check `Credits` and `ExpiresAt` before submitting a quote. Use `QuoteKinds` for the operation names.

```csharp
using Imazeo;
using Imazeo.Models;

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var quote = await client.Credits.QuoteAsync(new CreditQuoteInput
{
    Kind = QuoteKinds.CodeQr, Units = 1
});
var processing = new ProcessingOptions
{
    QuoteId = quote.Id ?? throw new InvalidOperationException("Missing quote ID."),
    IdempotencyKey = Guid.NewGuid().ToString()
};
var result = await client.Qr.GenerateAsync(
    new QrGenerateInput { Content = "https://imazeo.com/docs/", Format = "svg" },
    CancellationToken.None, processing);
Console.WriteLine($"Received {result.Data.Length} bytes for request {result.RequestId}");
```

Keep the key and operation kind with the submitted work. `ProcessingOptions` sends `X-Quote-ID` and `Idempotency-Key`. The SDK does not retry automatically. When `ReplayEnabled` is true and a response is interrupted, use `Operations.LookupAsync` with the original `ProcessingLookupInput.Kind` and `Key`. Inspect `State`, `HasResult` and `ResultExpiresAt` with `Operations.GetAsync`. `ResultAsync` returns `BinaryResult` or a `JsonElement` containing the retained data. Use a new key for changed inputs.

## Images, transforms and codes

| Task | How to call it |
| --- | --- |
| Work with originals | `Images.UploadAsync` returns an image record. Use its `Id` with `GetAsync`, `DownloadAsync` or `DeleteAsync`. `Images.ListAsync` supports filename prefix search through `PageParams.Q`. |
| Transform | Set exactly one of `TransformRequest.ImageId` and `Url`. Choose `TransformModes.Ephemeral` for bytes only. Use `Transforms.ListAsync` and `GetAsync` for stored transformations. |
| Reuse cached bytes | Supply a previous ETag as `ifNoneMatch` to `Transforms.DownloadAsync`. When `NotModified` is true, reuse your existing file. |
| Generate static codes | Provide QR content or a barcode type and content. Both return PNG or SVG bytes. Use `BarcodeTypes` for supported symbologies. |
| Manage dynamic QR codes | Check `DynamicCodes.CapabilitiesAsync`. Pass a UUIDv4 to `CreateAsync` with a name and destination. Encode the returned `RedirectUrl` in the QR. For `UpdateAsync`, use the current `ExpectedRevision` and a new UUIDv4. Saved QR options must encode that redirect URL. |
| Review scans | `AnalyticsAsync` returns metrics. `ExportAnalyticsAsync` returns CSV bytes. Keep scan and destination information private. |

## PDF tools

Use one-based page numbers. For `RenderAsync` or `ExtractAsync` supply `Pages` or a `RangeStart` and `RangeEnd` pair. Rendering defaults to page one and also accepts `All = true`. For a single page, read `BinaryResult.Data`. For multiple pages, decode each `PdfMultiPageRenderResult.Pages` entry with `Convert.FromBase64String(page.Data)`.

| Goal | Methods on `client.Pdf` | Controls and results |
| --- | --- | --- |
| Inspect | `InfoAsync`, `MetadataSourceAsync`, `FormFieldsSourceAsync` | Read page sizes, rotation, optional inspection details, metadata or form fields. Check the field’s `Editable` flag and options. |
| Rearrange | `MergeAsync`, `ExtractAsync`, `ThumbnailsAsync`, `OrganizeAsync` | Supply files in order. Each `PdfPageEdit` specifies a page, rotation of 0, 90, 180 or 270 degrees, and one-based source index. A thumbnail can be null. |
| Split | `SplitAsync` | Omit `ranges` for individual pages or provide grouped ranges. Each part contains `Start`, `End` and PDF bytes in `Pdf`. |
| Extract content | `TextAsync`, `ImagesAsync` | Decode text with `Encoding.UTF8.GetString(result.Data)`. Each extracted image includes its page, dimensions and PNG bytes. |
| Edit metadata | `MetadataAsync` | Omit a property to retain it. Pass an empty string to clear it. |
| Fill forms | `FormFieldsAsync` | Send only changed fields. Use strings for text and single choices, booleans for checkboxes, and arrays of export values for multiple selections. Pass null to clear a single dropdown or list choice. |
| Optimize | `CompressAsync`, `FlattenAsync`, `RepairAsync` | Compression accepts `lossless`, `balanced` or `strong`. Flatten `forms`, `annotations` or `both`. |
| Add searchable text or archive | `OcrAsync`, `PdfAAsync` | OCR accepts `eng`, `spa` or `fra` with `standard` or `high` quality. Select PDF/A part 1, 2 or 3. |
| Add marks | `WatermarkAsync`, `PageNumbersAsync` | Supply `PdfTextWatermark` or `PdfImageWatermark`. Opacity is a percentage from 1 to 100. Page numbering supports `number`, `page` and `page-of-total`. |
| Change dimensions | `CropSourceAsync`, `CropAsync`, `ResizeAsync` | Use `A4` or `Letter` with optional orientation, or `custom` with width and height in millimeters. Scaling accepts `fit`, `fill` or `stretch`. |
| Redact | `RedactSourceAsync`, `RedactAsync` | Inspect the source PNG, submit boxes for specific pages and review the exported PDF. |
| Manage passwords | `ProtectAsync`, `UnlockAsync` | Send the password with the PDF. Restricted PDFs require the owner password for unlocking. |

Crop and redaction boxes use integer edges in thousandths of the displayed page from the upper left. Cropping changes the visible area. Use redaction to remove sensitive content.

### Preview an edit

Metadata, forms, OCR, PDF/A, flattening, repair, watermarks, page numbering, cropping, resizing and redaction support `preview: true`. `PdfDocumentResult.Data` contains the complete PDF in either mode. A preview also includes `PageCount` and can include a PNG in `FirstPage`. Check `PreviewPageNumber` when present. Save the PDF from the same response to avoid a second export.

```csharp
using Imazeo;
using Imazeo.Models;

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var source = await File.ReadAllBytesAsync("delivery-note.pdf");
var numbered = await client.Pdf.PageNumbersAsync(source,
    new PdfPageNumbersOptions(NumberFormat: "page-of-total", Position: "bottom-center"),
    preview: true);
Console.WriteLine($"PDF bytes {numbered.Data.Length}, preview bytes {numbered.FirstPage?.Length ?? 0}");
```

## Direct conversions

| Input | Method | Options |
| --- | --- | --- |
| DOCX, XLSX, PPTX | `Pdf.DocxToPdfAsync`, `Pdf.XlsxToPdfAsync`, `Pdf.PptxToPdfAsync` | Use the matching source options for pages, sheets or slides. Set output paper, orientation, margins in millimeters, password and preview in `PdfLayout`. Spreadsheet paper settings are separate. |
| HTML and CSS | `Pdf.HtmlToPdfAsync`, `Conversions.CaptureHtmlAsync` | Embed assets. Scripts and external network and file access are blocked. HTML capture returns image bytes. |
| Website | `Pdf.WebsiteToPdfAsync` | Provide a public URL. Use `Capture` for viewport, element or clip selection. |
| Image | `Pdf.ImageToPdfAsync` | Provide a stored image ID or a public URL. Omit image format, quality and storage mode. |

For a direct PDF conversion, set `Preview = true` in the input or the Office `pdf` argument. Read the resulting PDF from `Data`. These methods complete in one request.

## Image conversion jobs

Check `Conversions.CapabilitiesAsync` for engine availability and limits. Submit Office files with `DOCXAsync`, `XLSXAsync` or `PPTXAsync` and the corresponding `DocxRender`, `XlsxRender` or `PptxRender` quote. Use `WebsiteAsync` with `WebsiteCapture` for a public page. All four submissions require a quote ID and an idempotency key.

```csharp
using Imazeo;
using Imazeo.Models;

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var quote = await client.Credits.QuoteAsync(new() { Kind = QuoteKinds.WebsiteCapture, Units = 1 });
var key = Guid.NewGuid().ToString();
var job = await client.Conversions.WebsiteAsync("https://imazeo.com/",
    new ProcessingOptions
    {
        QuoteId = quote.Id ?? throw new InvalidOperationException("Missing quote ID."),
        IdempotencyKey = key
    },
    new WebsiteOptions { Mode = "viewport", Width = 1440, Height = 900, Format = "png" });
Console.WriteLine($"Job {job.Id} is {job.Status}");
```

Recover interrupted submissions with `Conversions.LookupAsync(key)`. Poll `GetAsync(jobId)` with bounded backoff until `completed`, `failed` or `cancelled`. Use `CancelAsync` to request cancellation. Before a completed result expires, use `DownloadAsync` for bytes or `SaveAsync` for a stored artifact.

## Stored outputs and errors

- Image, transform, artifact, output and dynamic code lists use `PagedResult<T>` with `Items`, `Page`, `Limit`, `Total`, `Pages` and `RequestId`. Request each page explicitly. `Conversions.ListAsync(engine)` returns a list of jobs.
- Use `Outputs.SummaryWithScopeAsync("generated")` and pass `scope` with value `generated` in the query dictionary to `Outputs.ListAsync` for generated files.
- `Artifacts.SaveAsync` takes an upload plus `ArtifactSaveInput`. Use `ArtifactKinds` and the exact content type. Save split PDFs individually as `pdf_split`, extracted PNGs as `pdf_images` and text as `pdf_text` with `text/plain`. Supply `Password` for `pdf_protect` and for password-protected generated PDFs. Keep credentials and document contents out of `RequestSnapshot`.
- Catch `Imazeo.Errors.ImazeoError`. Inspect `Status`, `Code` and `RequestId`. Network errors can lack an HTTP status. Correct validation, permission or credit issues before resubmitting. See [API errors](https://imazeo.com/docs/errors/).
