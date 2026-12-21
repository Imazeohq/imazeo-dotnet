using System.Text.Json;
using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed class OperationsResource : ProjectResource
{
    internal OperationsResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
        : base(http, projectId) { }

    public Task<ProcessingStatus> GetAsync(string id, CancellationToken cancellationToken = default)
        => Json<ProcessingStatus>(HttpMethod.Get, ["operations", id], ct: cancellationToken);

    public Task<ProcessingStatus> LookupAsync(ProcessingLookupInput input, CancellationToken cancellationToken = default)
        => Json<ProcessingStatus>(HttpMethod.Post, ["operations", "lookup"], input, ct: cancellationToken);

    public async Task<object> ResultAsync(string id, CancellationToken cancellationToken = default)
    {
        var url = await Url(["operations", id, "result"], null, cancellationToken).ConfigureAwait(false);
        var result = await Http.RequestMediaAsync<JsonElement>(HttpMethod.Get, url, null,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return result is JsonSuccess<JsonElement> json ? json.Data : result;
    }
}
