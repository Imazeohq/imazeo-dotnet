using Imazeo;
using Imazeo.Models;

if (args.Length != 1) throw new ArgumentException("Pass the path to a JPEG, PNG or WebP image.");
var contentType = Path.GetExtension(args[0]).ToLowerInvariant() switch
{
    ".jpg" or ".jpeg" => "image/jpeg",
    ".png" => "image/png",
    ".webp" => "image/webp",
    _ => throw new ArgumentException("Choose a JPEG, PNG or WebP file.")
};
if (File.Exists("out.webp")) throw new IOException("Move out.webp before running this example.");

using var client = new ImazeoClient(new ImazeoOptions
{
    ApiKey = Environment.GetEnvironmentVariable("IMAZEO_API_KEY")
        ?? throw new InvalidOperationException("Set IMAZEO_API_KEY in the server environment.")
});

var image = await client.Images.UploadAsync(new UploadSource
{
    Data = await File.ReadAllBytesAsync(args[0]),
    Filename = Path.GetFileName(args[0]),
    ContentType = contentType
});
Console.WriteLine($"Stored original {image.Id} in the project.");

var result = await client.Transforms.CreateAsync(new TransformRequest
{
    ImageId = image.Id,
    Mode = TransformModes.Ephemeral,
    Transform = new TransformSpec { Width = 800, Format = "webp", Quality = 80 }
});
await using var output = File.Open("out.webp", FileMode.CreateNew, FileAccess.Write);
await output.WriteAsync(result.Data);
Console.WriteLine($"Saved out.webp (request {result.RequestId})");
