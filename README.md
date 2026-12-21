# Imazeo for .NET

[![NuGet version](https://img.shields.io/nuget/v/Imazeo)](https://www.nuget.org/packages/Imazeo)
[![NuGet downloads](https://img.shields.io/nuget/dt/Imazeo)](https://www.nuget.org/packages/Imazeo)
[![SDK verification](https://github.com/Imazeohq/imazeo-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/Imazeohq/imazeo-dotnet/actions/workflows/ci.yml)
[![MIT license](https://img.shields.io/github/license/Imazeohq/imazeo-dotnet)](https://github.com/Imazeohq/imazeo-dotnet/blob/main/LICENSE)

Use the official Imazeo SDK in server-side .NET applications to transform images, work with PDFs, render documents and websites, and generate QR codes and barcodes. The SDK targets `net8.0` and has no third-party runtime dependencies.

[SDK documentation](https://imazeo.com/docs/sdks/) · [SDK guide](https://github.com/Imazeohq/imazeo-dotnet/blob/main/GUIDE.md) · [API reference](https://imazeo.com/docs/api-reference/) · [NuGet releases](https://www.nuget.org/packages/Imazeo#versions-body-tab)

## Generate a QR code

Add the package to your .NET project.

```sh
dotnet add package Imazeo
```

Create a [project API key](https://app.imazeo.com/api-keys/) and provide it to the server process as `IMAZEO_API_KEY`. Keep it out of source control, browser code and distributed apps.

Run this console program in a directory where `qr.png` does not exist. Generation uses project credits.

```csharp
using Imazeo;
using Imazeo.Models;

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var qr = await client.Qr.GenerateAsync(new QrGenerateInput
{
    Content = "https://imazeo.com/docs/",
    Format = "png",
    Size = 384
});
await using var output = File.Open("qr.png", FileMode.CreateNew, FileAccess.Write);
await output.WriteAsync(qr.Data);
Console.WriteLine($"Saved qr.png (request {qr.RequestId})");
```

Reuse the client for requests made with the same key. It resolves the project from `GET /v1/api-key/context` and caches the project ID. The default API origin is `https://api.imazeo.com`.

## Choose a workflow

| Task | Start with |
| --- | --- |
| Upload an image and return WebP bytes | `Images.UploadAsync` and `Transforms.CreateAsync` |
| Inspect, render or combine PDFs | `Pdf.InfoAsync`, `Pdf.RenderAsync` and `Pdf.MergeAsync` |
| Render a document or website as an image | `Conversions.CapabilitiesAsync` and `Credits.QuoteAsync` |
| Generate static or editable codes | `Qr.GenerateAsync`, `Barcodes.GenerateAsync` and `DynamicCodes.CapabilitiesAsync` |
| Recover a processing result | `Operations.LookupAsync` and `Operations.ResultAsync` |
| Find stored files | `Outputs.ListAsync` and `Artifacts.DownloadAsync` |

Use the guide at the Git tag matching your installed package for version-specific methods. The [example projects](https://github.com/Imazeohq/imazeo-dotnet/tree/main/examples) build against the source in their checkout.

## Handle failures

Catch `Imazeo.Errors.ImazeoError` and record its `Status`, `Code` and `RequestId` when available. Keep file contents, passwords, destinations and keys out of logs. Check an interrupted operation before submitting it again. See the [error guide](https://imazeo.com/docs/errors/).

[MIT license](https://github.com/Imazeohq/imazeo-dotnet/blob/main/LICENSE)
