using System.Security.Claims;
using Argus.Web.Data.Entities;

namespace Argus.Web.Services;

public interface IClientAppService
{
    Task<IReadOnlyList<ClientApp>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ClientApp?> GetByClientIdAsync(string clientId, CancellationToken cancellationToken = default);


    // AA-69: the one access rule. Every page with a client's data asks these, never GetAllAsync / GetByClientIdAsync.
    /// <summary>The client apps this user may see: every one for an Admin, the assigned ones for an Operator.</summary>
    Task<IReadOnlyList<ClientApp>> GetVisibleAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);

    /// <summary>The client app, or null when it doesn't exist or this user may not see it (the caller answers 404 either way).</summary>
    Task<ClientApp?> GetVisibleByClientIdAsync(ClaimsPrincipal user, string clientId, CancellationToken cancellationToken = default);

    /// <summary>Every Operator's assigned client app ids, by user id (the Operators page).</summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetAssignmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces one Operator's client apps.</summary>
    Task SetAssignmentsAsync(string userId, IReadOnlyCollection<int> clientAppIds, CancellationToken cancellationToken = default);

    Task<ClientApp> CreateAsync(string clientId, string name, CancellationToken cancellationToken = default);

    /// <summary>Saves the name, suspended flag and health thresholds. False when the client doesn't exist; throws ValidationException on invalid values.</summary>
    Task<bool> UpdateAsync(string clientId, ClientAppSettings settings, CancellationToken cancellationToken = default);

    /// <summary>Deletes the client app and all its data (charts, data points, incidents, errors). False when it doesn't exist.</summary>
    Task<bool> DeleteAsync(string clientId, CancellationToken cancellationToken = default);

    /// <summary>Switches maintenance mode and sends MaintenanceModeChanged to the client. False when the client doesn't exist.</summary>
    Task<bool> SetMaintenanceAsync(string clientId, bool enabled, string? message, CancellationToken cancellationToken = default);
}