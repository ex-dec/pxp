using ProxmoxProvisioner.API.Domain.Entities;

namespace ProxmoxProvisioner.API.Application.Interfaces.Repositories;

public interface IWgClientRepository
{
    Task<List<WgClient>> GetActiveByOwnerAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string ownerId, string name, CancellationToken cancellationToken = default);
    Task<WgClient?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WgClient?> GetByWgClientIdAsync(string wgClientId, CancellationToken cancellationToken = default);
    Task CreateAsync(WgClient client, CancellationToken cancellationToken = default);
    Task UpdateAsync(WgClient client, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
