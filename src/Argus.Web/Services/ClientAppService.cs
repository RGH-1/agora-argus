using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Argus.Web.Data;
using Argus.Contracts;
using Argus.Contracts.Outbound;
using Argus.Web.Data.Entities;
using Argus.Web.Repositories;

namespace Argus.Web.Services;

public class ClientAppService(IClientAppRepository clientAppRepository, IClientNotifier notifier) : IClientAppService
{
    public Task<IReadOnlyList<ClientApp>> GetAllAsync(CancellationToken cancellationToken = default) =>
        clientAppRepository.GetAllAsync(cancellationToken);

    public Task<ClientApp?> GetByClientIdAsync(string clientId, CancellationToken cancellationToken = default) =>
        clientAppRepository.GetByClientIdAsync(clientId, cancellationToken);


    public async Task<IReadOnlyList<ClientApp>> GetVisibleAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (user.IsInRole(ArgusRoles.Admin)) return await clientAppRepository.GetAllAsync(cancellationToken);

        // Anyone else sees only what an Admin assigned; no user id (not logged in) sees nothing.
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null ? [] : await clientAppRepository.GetAssignedAsync(userId, cancellationToken);
    }

    public async Task<ClientApp?> GetVisibleByClientIdAsync(ClaimsPrincipal user, string clientId, CancellationToken cancellationToken = default) =>
        (await GetVisibleAsync(user, cancellationToken)).FirstOrDefault(app => app.ClientId == clientId);

    public Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetAssignmentsAsync(CancellationToken cancellationToken = default) =>
        clientAppRepository.GetAssignmentsAsync(cancellationToken);

    public Task SetAssignmentsAsync(string userId, IReadOnlyCollection<int> clientAppIds, CancellationToken cancellationToken = default) =>
        clientAppRepository.SetAssignmentsAsync(userId, clientAppIds, cancellationToken);

    public async Task<ClientApp> CreateAsync(string clientId, string name, CancellationToken cancellationToken = default)
    {
        clientId = clientId?.Trim() ?? string.Empty;
        if (!ArgusClientId.IsValid(clientId))
            throw new ArgumentException("ClientId must be 1-50 lowercase letters, digits or '-'.", nameof(clientId));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (await clientAppRepository.ExistsAsync(clientId, cancellationToken))
            throw new InvalidOperationException($"A client app with ClientId '{clientId}' already exists.");

        var clientApp = new ClientApp { ClientId = clientId, Name = name.Trim() };
        await clientAppRepository.AddAsync(clientApp, cancellationToken);
        return clientApp;
    }

    public async Task<bool> UpdateAsync(string clientId, ClientAppSettings settings, CancellationToken cancellationToken = default)
    {
        // The form checked these too, but the service is the last line: every caller gets the same rules.
        Validator.ValidateObject(settings, new ValidationContext(settings), validateAllProperties: true);

        var client = await clientAppRepository.GetByClientIdAsync(clientId, cancellationToken);
        if (client is null) return false;

        client.Name = settings.Name.Trim();
        client.IsSuspended = settings.IsSuspended;
        client.HeartbeatTimeoutSec = settings.HeartbeatTimeoutSec;
        client.SlowDbMs = settings.SlowDbMs;
        client.MaxErrorRatePercent = settings.MaxErrorRatePercent;
        await clientAppRepository.SaveAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(string clientId, CancellationToken cancellationToken = default)
    {
        var client = await clientAppRepository.GetByClientIdAsync(clientId, cancellationToken);
        if (client is null) return false;

        clientAppRepository.Remove(client);
        await clientAppRepository.SaveAsync(cancellationToken);
        return true;
    }


    public async Task<bool> SetMaintenanceAsync(string clientId, bool enabled, string? message, CancellationToken cancellationToken = default)
    {
        if (message?.Length > 200) throw new ArgumentException("The maintenance message can be at most 200 characters.", nameof(message));

        var client = await clientAppRepository.GetByClientIdAsync(clientId, cancellationToken);
        if (client is null) return false;

        client.InMaintenance = enabled;
        client.MaintenanceMessage = enabled && !string.IsNullOrWhiteSpace(message) ? message.Trim() : null;
        await clientAppRepository.SaveAsync(cancellationToken);

        // Saved first, so Argus and the client never disagree about a switch that didn't happen.
        await notifier.SendAsync(client.ClientId,
            new MaintenanceModeChanged { Enabled = enabled, Message = client.MaintenanceMessage }, cancellationToken);
        return true;
    }
}