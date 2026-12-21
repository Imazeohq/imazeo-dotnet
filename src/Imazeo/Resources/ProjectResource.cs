using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public abstract class ProjectResource
{
    private protected readonly HttpTransport Http;
    private readonly Func<CancellationToken, Task<string>> _projectId;

    private protected ProjectResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
    {
        Http = http;
        _projectId = projectId;
    }

    private protected async Task<string> Url(string[] parts, object? query, CancellationToken ct)
    {
        var id = await _projectId(ct).ConfigureAwait(false);
        var url = Http.Path(["projects", id, .. parts]);
        if (query is null) return url;

        // Use JSON's culture-independent numbers and lowercase booleans in query strings.
        var fields = new List<string>();
        foreach (var field in JsonSerializer.SerializeToElement(query, HttpTransport.JsonOptions).EnumerateObject())
        {
            if (field.Value.ValueKind == JsonValueKind.Null) continue;
            var value = field.Value.ValueKind == JsonValueKind.String
                ? field.Value.GetString()!
                : field.Value.GetRawText();
            fields.Add(Uri.EscapeDataString(field.Name) + "=" + Uri.EscapeDataString(value));
        }
        return fields.Count == 0 ? url : url + "?" + string.Join("&", fields);
    }

    private protected async Task<T> Json<T>(HttpMethod method, string[] parts, object? body = null,
        object? query = null, ProcessingOptions? processing = null, CancellationToken ct = default)
    {
        var url = await Url(parts, query, ct).ConfigureAwait(false);
        var result = await Http.RequestJsonAsync<T>(method, url, body,
            headers: processing?.Headers(), cancellationToken: ct).ConfigureAwait(false);
        return result.Data;
    }

    private protected async Task<PagedResult<T>> Page<T>(string[] parts, object? query, CancellationToken ct)
    {
        var url = await Url(parts, query, ct).ConfigureAwait(false);
        var result = await Http.RequestJsonAsync<List<T>>(HttpMethod.Get, url, cancellationToken: ct)
            .ConfigureAwait(false);
        return new PagedResult<T>
        {
            Items = result.Data,
            Page = result.Meta.Page ?? 1,
            Limit = result.Meta.Limit ?? 20,
            Total = result.Meta.Total ?? result.Data.Count,
            Pages = result.Meta.Pages ?? 1,
            RequestId = result.Meta.RequestId
        };
    }

    private protected async Task<BinaryResult> Binary(string[] parts, object? query, CancellationToken ct)
    {
        var url = await Url(parts, query, ct).ConfigureAwait(false);
        return await Http.RequestBinaryAsync(HttpMethod.Get, url, cancellationToken: ct).ConfigureAwait(false);
    }
}
