using Argus.Web.Data;
using Argus.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Argus.Web.Repositories;

public class MetricRepository(ArgusDbContext dbContext) : IMetricRepository
{
    public async Task<IReadOnlyList<MetricDefinition>> GetDefinitionsAsync(int clientAppId, CancellationToken cancellationToken = default) =>
        await dbContext.MetricDefinitions.AsNoTracking()
            .Where(metric => metric.ClientAppId == clientAppId)
            .OrderBy(metric => metric.Id)
            .ToListAsync(cancellationToken);

    // Client, name and time: exactly the DataPoints index, so SQL Server reads only the rows the chart needs.
    public async Task<IReadOnlyList<DataPoint>> GetPointsAsync(int clientAppId, string name, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await dbContext.DataPoints.AsNoTracking()
            .Where(point => point.ClientAppId == clientAppId && point.Name == name
                && point.TimestampUtc >= fromUtc && point.TimestampUtc < toUtc)
            .ToListAsync(cancellationToken);



    public Task<MetricDefinition?> GetDefinitionAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.MetricDefinitions.Include(metric => metric.ClientApp).FirstOrDefaultAsync(metric => metric.Id == id, cancellationToken);

    // Reads only the (ClientAppId, Name) part of the DataPoints index, not the rows themselves.
    public async Task<IReadOnlyList<string>> GetSourcesAsync(int clientAppId, CancellationToken cancellationToken = default) =>
        await dbContext.DataPoints
            .Where(point => point.ClientAppId == clientAppId)
            .Select(point => point.Name)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

    public Task<bool> NameTakenAsync(int clientAppId, string name, int? exceptId, CancellationToken cancellationToken = default) =>
        dbContext.MetricDefinitions.AnyAsync(metric => metric.ClientAppId == clientAppId && metric.Name == name && metric.Id != exceptId, cancellationToken);

    public void Add(MetricDefinition metric) => dbContext.MetricDefinitions.Add(metric);

    public void Remove(MetricDefinition metric) => dbContext.MetricDefinitions.Remove(metric);

    public Task SaveAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}