using System.ComponentModel.DataAnnotations;
using Argus.Web.Data.Entities;

namespace Argus.Web.Services;

/// <summary>
/// The metric builder's fields (§4.3). Everything is a fixed list except the name and the optional alert,
/// so there's no formula to parse. The same rules check the form (MVC) and MetricService.
/// </summary>
public class MetricDefinitionForm
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>A data name the client has sent, e.g. "post.liked" (checked by MetricService).</summary>
    [Required, StringLength(100), Display(Name = "Data")]
    public string Source { get; set; } = string.Empty;

    // EnumDataType rejects numbers outside the list: a posted "Aggregation=99" would otherwise bind to an undefined enum.
    [EnumDataType(typeof(MetricAggregation))]
    public MetricAggregation Aggregation { get; set; } = MetricAggregation.Count;

    [EnumDataType(typeof(TimeBucket)), Display(Name = "Time bucket")]
    public TimeBucket Bucket { get; set; } = TimeBucket.Day;

    [EnumDataType(typeof(MetricGroupBy)), Display(Name = "Group by")]
    public MetricGroupBy GroupBy { get; set; } = MetricGroupBy.None;

    [EnumDataType(typeof(ChartType)), Display(Name = "Chart")]
    public ChartType Chart { get; set; } = ChartType.Line;

    /// <summary>Optional. Stored for the metric alerts (stretch AA-64); nothing checks it yet.</summary>
    [Range(typeof(decimal), "-99999999999999", "99999999999999"), Display(Name = "Alert above")]
    public decimal? AlertAbove { get; set; }
}