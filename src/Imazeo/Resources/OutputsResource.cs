using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed class OutputsResource : ProjectResource
{
    internal OutputsResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
        : base(http, projectId) { }

    public Task<OutputsSummary> SummaryAsync(CancellationToken cancellationToken = default)
        => Json<OutputsSummary>(HttpMethod.Get, ["outputs", "summary"], ct: cancellationToken);

    public Task<OutputsSummary> SummaryWithScopeAsync(string scope, CancellationToken cancellationToken = default)
        => Json<OutputsSummary>(HttpMethod.Get, ["outputs", "summary"], query: new { scope }, ct: cancellationToken);

    public Task<PagedResult<OutputRow>> ListAsync(Dictionary<string, object?>? query = null, CancellationToken cancellationToken = default)
        => Page<OutputRow>(["outputs"], query, cancellationToken);
}
