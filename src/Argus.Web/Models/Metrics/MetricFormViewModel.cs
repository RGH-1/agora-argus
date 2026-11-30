using Argus.Web.Data.Entities;
using Argus.Web.Services;

namespace Argus.Web.Models.Metrics;

/// <summary>The metric builder page, for a new chart (Id is null) or an existing one.</summary>
public class MetricFormViewModel
{
    public required ClientApp Client { get; init; }
    public int? Id { get; init; }
    public MetricDefinitionForm Form { get; init; } = new();

    /// <summary>The "Data" dropdown: the names this client has sent.</summary>
    public required IReadOnlyList<string> Sources { get; init; }
}