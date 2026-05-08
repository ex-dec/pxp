using ProxmoxProvisioner.API.Domain.Entities;

namespace ProxmoxProvisioner.API.Application.Interfaces.Repositories;

public interface IServerRepository
{
    Task<List<PveServer>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<List<PveServer>> GetActiveByOwnerAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<PveServer?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task CreateAsync(PveServer server, CancellationToken cancellationToken = default);
    Task UpdateAsync(PveServer server, CancellationToken cancellationToken = default);
}
