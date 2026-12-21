using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed class ArtifactsResource : ProjectResource
{
    internal ArtifactsResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
        : base(http, projectId) { }

    public Task<PagedResult<ToolArtifact>> ListAsync(Dictionary<string, object?>? query = null,
        CancellationToken cancellationToken = default)
        => Page<ToolArtifact>(["tools", "artifacts"], query, cancellationToken);

    public Task<ToolArtifact> GetAsync(string id, CancellationToken cancellationToken = default)
        => Json<ToolArtifact>(HttpMethod.Get, ["tools", "artifacts", id], ct: cancellationToken);

    public Task<MessageResult> DeleteAsync(string id, CancellationToken cancellationToken = default)
        => Json<MessageResult>(HttpMethod.Delete, ["tools", "artifacts", id], ct: cancellationToken);

    public Task<BinaryResult> DownloadAsync(string id, CancellationToken cancellationToken = default)
        => Binary(["tools", "artifacts", id, "content"], null, cancellationToken);

    public async Task<ToolArtifact> SaveAsync(UploadSource source, ArtifactSaveInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.Kind == ArtifactKinds.PdfProtect && string.IsNullOrEmpty(input.Password))
            throw new ArgumentException("A protected PDF requires its password for validation.", nameof(input));
        if (input.Password is not null && input.Kind is not (ArtifactKinds.PdfProtect or ArtifactKinds.PdfHtml
            or ArtifactKinds.PdfWebsite or ArtifactKinds.PdfDocx or ArtifactKinds.PdfXlsx
            or ArtifactKinds.PdfPptx or ArtifactKinds.PdfImage))
            throw new ArgumentException("Only protected or generated PDFs accept a password.", nameof(input));

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(input.Kind), "kind");
        form.Add(new StringContent(input.DisplayName), "displayName");
        form.Add(new StringContent(input.ContentType), "contentType");
        if (input.RequestSnapshot is not null)
            form.Add(new StringContent(JsonSerializer.Serialize(input.RequestSnapshot)), "requestSnapshot");
        if (input.SourceImageId is not null)
            form.Add(new StringContent(input.SourceImageId), "sourceImageId");
        if (input.Password is not null)
            form.Add(new StringContent(input.Password), "password");
        MultipartHelper.AppendFile(form, "file", MultipartHelper.PrepareUpload(source, "output.bin", input.ContentType));

        var url = await Url(["tools", "artifacts"], null, cancellationToken).ConfigureAwait(false);
        var result = await Http.RequestMultipartJsonAsync<ToolArtifact>(HttpMethod.Post, url, form,
            uploadLength: source.Data.Length, cancellationToken: cancellationToken).ConfigureAwait(false);
        return result.Data;
    }
}
