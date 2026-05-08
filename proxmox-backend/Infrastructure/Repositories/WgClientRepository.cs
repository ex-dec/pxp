using Microsoft.EntityFrameworkCore;
using ProxmoxProvisioner.API.Application.Interfaces.Repositories;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Infrastructure.DataContext;

namespace ProxmoxProvisioner.API.Infrastructure.Repositories;

public class WgClientRepository : IWgClientRepository
{
    private readonly ApplicationDbContext _context;

    public WgClientRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<WgClient>> GetActiveByOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default
    )
    {
        return _context.WgClients
            .Where(client => client.IsActive && client.OwnerId == ownerId)
            .Include(client => client.Owner)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsByNameAsync(
        string ownerId,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedName = name.Trim().ToLowerInvariant();
        return _context.WgClients.AnyAsync(
            client => client.IsActive
                      && client.OwnerId == ownerId
                      && client.Name.ToLower() == normalizedName,
            cancellationToken);
    }

    public Task<WgClient?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.WgClients
            .FirstOrDefaultAsync(client => client.Id == id && client.IsActive, cancellationToken);
    }

    public Task<WgClient?> GetByWgClientIdAsync(string wgClientId, CancellationToken cancellationToken = default)
    {
        return _context.WgClients
            .FirstOrDefaultAsync(client => client.WgClientId == wgClientId && client.IsActive, cancellationToken);
    }

    public async Task CreateAsync(WgClient client, CancellationToken cancellationToken = default)
    {
        _context.WgClients.Add(client);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(WgClient client, CancellationToken cancellationToken = default)
    {
        _context.WgClients.Update(client);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var client = await GetActiveByIdAsync(id, cancellationToken);
        if (client == null)
            return;

        client.IsActive = false;
        client.DeletedDate = DateTimeOffset.UtcNow;
        await UpdateAsync(client, cancellationToken);
    }
}
