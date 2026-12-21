using Imazeo;
using Imazeo.Models;

if (args.Length != 1) throw new ArgumentException("Pass the path to a PDF.");
if (File.Exists("numbered.pdf") || File.Exists("preview.png"))
    throw new IOException("Move numbered.pdf and preview.png before running this example.");

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var pdf = await File.ReadAllBytesAsync(args[0]);
var result = await client.Pdf.PageNumbersAsync(pdf,
    new PdfPageNumbersOptions(Position: "bottom-center", NumberFormat: "page-of-total"), preview: true);

await using var output = File.Open("numbered.pdf", FileMode.CreateNew, FileAccess.Write);
await output.WriteAsync(result.Data);
Console.WriteLine($"Saved numbered.pdf ({result.PageCount} pages)");
if (result.FirstPage is { } png)
{
    await using var preview = File.Open("preview.png", FileMode.CreateNew, FileAccess.Write);
    await preview.WriteAsync(png);
    Console.WriteLine($"Saved preview.png for page {result.PreviewPageNumber ?? 1}");
}
