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
