using Argus.Web.Data.Entities;

namespace Argus.Web.Repositories;

public interface IClientAppRepository
{
    Task<IReadOnlyList<ClientApp>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ClientApp?> GetByClientIdAsync(string clientId, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string clientId, CancellationToken cancellationToken = default);
    Task AddAsync(ClientApp clientApp, CancellationToken cancellationToken = default);

    /// <summary>Removed on SaveAsync, with all its data: every table's foreign key to ClientApps cascades.</summary>
    void Remove(ClientApp clientApp);

    /// <summary>The client apps assigned to one Operator, by name.</summary>
    Task<IReadOnlyList<ClientApp>> GetAssignedAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Every Operator's assigned client app ids, by user id.</summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetAssignmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces one Operator's assignments and saves. Ids that aren't client apps are ignored.</summary>
    Task SetAssignmentsAsync(string userId, IReadOnlyCollection<int> clientAppIds, CancellationToken cancellationToken = default);

    Task SaveAsync(CancellationToken cancellationToken = default);
}