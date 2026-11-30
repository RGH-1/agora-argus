using Argus.Web.Data.Entities;

namespace Argus.Web.Repositories;

/// <summary>The dashboard's reads (§4.3) and the metric builder's changes: a client's charts and the data points they are built from.</summary>
public interface IMetricRepository
{
    /// <summary>The client's charts in the order they were created.</summary>
    Task<IReadOnlyList<MetricDefinition>> GetDefinitionsAsync(int clientAppId, CancellationToken cancellationToken = default);

    /// <summary>The client's data points with this name from fromUtc (included) to toUtc (excluded).</summary>
    Task<IReadOnlyList<DataPoint>> GetPointsAsync(int clientAppId, string name, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);


    /// <summary>One chart with its client, tracked so SaveAsync stores changes. Null when it doesn't exist.</summary>
    Task<MetricDefinition?> GetDefinitionAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The distinct data names the client has sent, A to Z: the metric builder's "Data" dropdown.</summary>
    Task<IReadOnlyList<string>> GetSourcesAsync(int clientAppId, CancellationToken cancellationToken = default);

    /// <summary>True when another chart of the client already has this name (the name is unique per client).</summary>
    Task<bool> NameTakenAsync(int clientAppId, string name, int? exceptId, CancellationToken cancellationToken = default);

    void Add(MetricDefinition metric);
    void Remove(MetricDefinition metric);
    Task SaveAsync(CancellationToken cancellationToken = default);
}