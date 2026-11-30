using Argus.Web.Data;
using Argus.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Argus.Web.Repositories;

public class ClientAppRepository(ArgusDbContext dbContext) : IClientAppRepository
{
    public async Task<IReadOnlyList<ClientApp>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.ClientApps.AsNoTracking().OrderBy(app => app.Name).ToListAsync(cancellationToken);

    public Task<ClientApp?> GetByClientIdAsync(string clientId, CancellationToken cancellationToken = default) =>
        dbContext.ClientApps.FirstOrDefaultAsync(app => app.ClientId == clientId, cancellationToken);

    public Task<bool> ExistsAsync(string clientId, CancellationToken cancellationToken = default) =>
        dbContext.ClientApps.AnyAsync(app => app.ClientId == clientId, cancellationToken);

    public async Task AddAsync(ClientApp clientApp, CancellationToken cancellationToken = default)
    {
        await dbContext.ClientApps.AddAsync(clientApp, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }


    public void Remove(ClientApp clientApp) => dbContext.ClientApps.Remove(clientApp);

    public async Task<IReadOnlyList<ClientApp>> GetAssignedAsync(string userId, CancellationToken cancellationToken = default) =>
        await dbContext.OperatorClientApps.AsNoTracking()
            .Where(access => access.UserId == userId)
            .Select(access => access.ClientApp)
            .OrderBy(app => app.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetAssignmentsAsync(CancellationToken cancellationToken = default) =>
        (await dbContext.OperatorClientApps.AsNoTracking().ToListAsync(cancellationToken))
            .GroupBy(access => access.UserId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<int>)group.Select(access => access.ClientAppId).ToList());

    public async Task SetAssignmentsAsync(string userId, IReadOnlyCollection<int> clientAppIds, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.ClientApps.Where(app => clientAppIds.Contains(app.Id)).Select(app => app.Id).ToListAsync(cancellationToken);
        dbContext.OperatorClientApps.RemoveRange(await dbContext.OperatorClientApps.Where(access => access.UserId == userId).ToListAsync(cancellationToken));
        dbContext.OperatorClientApps.AddRange(existing.Select(id => new OperatorClientApp { UserId = userId, ClientAppId = id }));
        await dbContext.SaveChangesAsync(cancellationToken); // one transaction: the old set and the new one never mix
    }


    public Task SaveAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}