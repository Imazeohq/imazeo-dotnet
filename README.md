# Imazeo (.NET)

Official server-side .NET SDK for Imazeo API v1. Transform images, work
with PDFs, render Office documents and public websites, generate QR codes and
barcodes, and manage saved outputs within an Imazeo project.

**Requires .NET 8+.** [NuGet](https://www.nuget.org/packages/Imazeo) · [API documentation](https://imazeo.com/docs/)

## Install

```bash
dotnet add package Imazeo
```

Create a project API key in the [Imazeo customer portal](https://app.imazeo.com/)
and set `IMAZEO_API_KEY` in your server environment. The SDK connects to
`https://api.imazeo.com` and discovers the project for the key by default.

## Quick start

```csharp
using Imazeo;
using Imazeo.Models;

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")!,
    // ProjectId = "…", // optional; otherwise resolved via /v1/api-key/context
});

var qr = await client.Qr.GenerateAsync(new QrGenerateInput
{
    Content = "https://imazeo.com",
    Format = "png",
    Size = 256,
});
await File.WriteAllBytesAsync("qr.png", qr.Data);
```

## API keys

Keep the project key in server-side configuration. The SDK sends it in
`X-API-Key` and refuses redirects by default to keep it on the configured origin.

## Resources

Available tools and limits depend on your project plan.

| Resource              | Methods                                                                                                |
| --------------------- | ------------------------------------------------------------------------------------------------------ |
| `client.Context`      | `GetAsync()` → project/key environment                                                                 |
| `client.Images`       | `UploadAsync`, `ListAsync` (`Page`/`Limit`/`Q`), `GetAsync`, `DeleteAsync`, `DownloadAsync`            |
| `client.Transforms`   | `CreateAsync`, `ListAsync`, `GetAsync`, `DownloadAsync` (`ifNoneMatch` → `NotModified`), `DeleteAsync` |
| `client.Qr`           | `GenerateAsync`                                                                                        |
| `client.Barcodes`     | `GenerateAsync`                                                                                        |
| `client.Pdf`          | `InfoAsync`, `RenderAsync`, `MergeAsync`, `ExtractAsync`                                               |
| `client.Credits`      | Quote processing credits for an operation and measurable units                                         |
| `client.Operations`   | Get status, look up by kind/key, and recover a temporary result                                        |
| `client.Conversions`  | DOCX, XLSX, PPTX and website jobs: capabilities, submit, list, lookup, get, cancel, download and save  |
| `client.DynamicCodes` | Capabilities, create, list, get, edit, scan analytics and CSV export                                   |
| `client.Artifacts`    | Save preview bytes, list, get, download and delete private artifacts                                   |
| `client.Outputs`      | List project outputs and retrieve counts by type                                                       |

### Upload + transform

```csharp
var image = await client.Images.UploadAsync(bytes, filename: "photo.jpg", contentType: "image/jpeg");

var output = await client.Transforms.CreateAsync(new TransformRequest
{
    ImageId = image.Id,
    Mode = TransformModes.Ephemeral,
    Transform = new TransformSpec { Width = 1200, Format = "webp", Quality = 85 },
});
// output.Data → byte[]
```

### Remote URL transform

```csharp
var output = await client.Transforms.CreateAsync(new TransformRequest
{
    Url = "https://imazeo.com/examples/assets/field-notebook.png",
    Transform = new TransformSpec { Width = 640, Format = "jpeg" },
});
```

### PDF

```csharp
var info = await client.Pdf.InfoAsync(pdfBytes);
var page = await client.Pdf.RenderAsync(pdfBytes, new PdfRenderOptions { Pages = "1", Format = "png" });
var merged = await client.Pdf.MergeAsync(new UploadSource[] { pdfA, pdfB });
var extracted = await client.Pdf.ExtractAsync(pdfBytes, new PdfExtractOptions { Pages = "1,2" });
```

## Errors

```csharp
using Imazeo.Errors;

try
{
    await client.Images.GetAsync(id);
}
catch (RateLimitError ex)
{
    Console.Error.WriteLine($"{ex.Code} {ex.RequestId}");
}
catch (ImazeoError ex)
{
    Console.Error.WriteLine($"{ex.Status} {ex.Code} {ex.Message}");
}
```

## Configuration

| Option               | Default                  | Notes                                         |
| -------------------- | ------------------------ | --------------------------------------------- |
| `ApiKey`             | required                 | Secret key                                    |
| `ProjectId`          | from context             | Path project                                  |
| `BaseUrl`            | `https://api.imazeo.com` | Origin only; `/v1` stripped if present        |
| `ApiVersion`         | `v1`                     | Allowlisted                                   |
| `TimeoutMs`          | `60000`                  | PDF uses 120s; QR/barcode/context 30s         |
| `AppName`            | —                        | Appended to User-Agent                        |
| `HttpClient`         | new owned client         | Prefer a shared client / `IHttpClientFactory` |
| `HttpMessageHandler` | —                        | Tests and custom handlers                     |

### HttpClient guidance

Do **not** create a new `HttpClient` per request. Either:

- let `ImazeoClient` own one long-lived instance, or
- pass a shared `HttpClient` from `IHttpClientFactory` via `ImazeoOptions.HttpClient` (the SDK will not dispose it).

Custom handlers should keep redirects disabled so `X-API-Key` stays on the configured origin.

## API version

- **API** path version: `v1` (configured via `ApiVersion`)

`ImazeoClient.ApiCompatibility` reports supported API versions.

## Integration guide

See the [integration guide](https://github.com/Imazeohq/imazeo-dotnet/blob/main/GUIDE.md) for image processing, multi-page PDF
responses, conversion jobs, dynamic QR, pagination and output retention.

## Development

```bash
dotnet test Imazeo.sln
dotnet build Imazeo.sln -c Release
```

Examples (require a live API key):

```bash
dotnet run --project examples/QrExample
dotnet run --project examples/UploadTransform -- path/to/image.jpg
```

## Barcode and PDF notes

Barcode generation requires `type` and string `content`. Optional `format` is
`png` or `svg` (default `png`); `includeText` defaults to `true`.
PDF merge uploads files in order as repeated multipart `file` parts.
Omit optional fields to use API defaults. Integer fields such as barcode scale
and image hue must be integers.

```csharp
await client.Barcodes.GenerateAsync(new BarcodeGenerateInput { Type = BarcodeTypes.Code128, Content = "IMAZEO-2026", Format = "svg", IncludeText = false });
```

## License

MIT
