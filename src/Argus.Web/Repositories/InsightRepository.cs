using Argus.Web.Data;
using Argus.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Argus.Web.Repositories;

public interface IInsightRepository
{
    /// <summary>The client's insights, newest first.</summary>
    Task<IReadOnlyList<Insight>> GetAllAsync(int clientAppId, CancellationToken cancellationToken = default);

    /// <summary>Adds and saves them in one transaction.</summary>
    Task AddAsync(IEnumerable<Insight> insights, CancellationToken cancellationToken = default);
}

public class InsightRepository(ArgusDbContext dbContext) : IInsightRepository
{
    public async Task<IReadOnlyList<Insight>> GetAllAsync(int clientAppId, CancellationToken cancellationToken = default) =>
        await dbContext.Insights.AsNoTracking()
            .Where(insight => insight.ClientAppId == clientAppId) // the (ClientAppId, CreatedAtUtc) index
            .OrderByDescending(insight => insight.CreatedAtUtc).ThenByDescending(insight => insight.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(IEnumerable<Insight> insights, CancellationToken cancellationToken = default)
    {
        dbContext.Insights.AddRange(insights);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}