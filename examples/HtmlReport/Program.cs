using Imazeo;
using Imazeo.Models;

if (File.Exists("inventory.pdf")) throw new IOException("Move inventory.pdf before running this example.");

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var result = await client.Pdf.HtmlToPdfAsync(new HtmlPdfInput
{
    Html = """
        <!doctype html>
        <html lang="en">
        <head><meta charset="utf-8"><title>Print stock</title></head>
        <body>
          <h1>Print stock</h1>
          <table>
            <thead><tr><th>Paper</th><th>Sheets on hand</th></tr></thead>
            <tbody>
              <tr><td>A4 matte</td><td>320</td></tr>
              <tr><td>A3 gloss</td><td>150</td></tr>
            </tbody>
          </table>
        </body>
        </html>
        """,
    Css = """
        body { font: 12pt sans-serif; color: #152746; }
        table { width: 100%; border-collapse: collapse; }
        th, td { text-align: left; padding: 8pt; border-bottom: 1pt solid #b9c7da; }
        th:last-child, td:last-child { text-align: right; }
        """,
    PaperSize = "A4",
    MarginTop = 18,
    MarginBottom = 18
});
await using var output = File.Open("inventory.pdf", FileMode.CreateNew, FileAccess.Write);
await output.WriteAsync(result.Data);
Console.WriteLine($"Saved inventory.pdf (request {result.RequestId})");
