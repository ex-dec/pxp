using ProxmoxProvisioner.API.Domain.Entities;

namespace ProxmoxProvisioner.API.Application.Interfaces.Repositories;

public interface IDatabaseRecordRepository
{
    Task<List<DatabaseRecord>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<DatabaseRecord?> GetActiveByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<List<DatabaseRecord>> GetActiveByOwnerAsync(string ownerId, CancellationToken cancellationToken = default);
    Task AddAsync(DatabaseRecord record, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(string name, string deletedBy, CancellationToken cancellationToken = default);
}
