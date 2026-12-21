using Imazeo.Http;
using Imazeo.Models;

namespace Imazeo.Resources;

public sealed class DynamicCodesResource : ProjectResource
{
    internal DynamicCodesResource(HttpTransport http, Func<CancellationToken, Task<string>> projectId)
        : base(http, projectId) { }

    public Task<DynamicCapabilities> CapabilitiesAsync(CancellationToken cancellationToken = default)
        => Json<DynamicCapabilities>(HttpMethod.Get, ["dynamic-codes", "capabilities"], ct: cancellationToken);

    public Task<PagedResult<DynamicCode>> ListAsync(Dictionary<string, object?>? query = null, CancellationToken cancellationToken = default)
        => Page<DynamicCode>(["dynamic-codes"], query, cancellationToken);

    public Task<DynamicCode> GetAsync(string id, CancellationToken cancellationToken = default)
        => Json<DynamicCode>(HttpMethod.Get, ["dynamic-codes", id], ct: cancellationToken);

    public Task<DynamicCode> CreateAsync(DynamicCreateInput input, string idempotencyKey, CancellationToken cancellationToken = default)
        => Json<DynamicCode>(HttpMethod.Post, ["dynamic-codes"], input,
            processing: new ProcessingOptions { IdempotencyKey = idempotencyKey }, ct: cancellationToken);

    public Task<DynamicCode> UpdateAsync(string id, DynamicEditInput input, string idempotencyKey, CancellationToken cancellationToken = default)
        => Json<DynamicCode>(HttpMethod.Patch, ["dynamic-codes", id], input,
            processing: new ProcessingOptions { IdempotencyKey = idempotencyKey }, ct: cancellationToken);

    public Task<ScanAnalytics> AnalyticsAsync(string id, Dictionary<string, object?>? query = null, CancellationToken cancellationToken = default)
        => Json<ScanAnalytics>(HttpMethod.Get, ["dynamic-codes", id, "analytics"], query: query, ct: cancellationToken);

    public Task<BinaryResult> ExportAnalyticsAsync(string id, Dictionary<string, object?>? query = null, CancellationToken cancellationToken = default)
        => Binary(["dynamic-codes", id, "analytics", "export"], query, cancellationToken);
}
