using Microsoft.EntityFrameworkCore;
using ProxmoxProvisioner.API.Application.Interfaces.Repositories;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Infrastructure.DataContext;

namespace ProxmoxProvisioner.API.Infrastructure.Repositories;

public class ServerRepository : IServerRepository
{
    private readonly ApplicationDbContext _context;

    public ServerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<PveServer>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return _context.Servers
            .Where(server => server.IsActive)
            .Include(server => server.Owner)
            .ToListAsync(cancellationToken);
    }

    public Task<List<PveServer>> GetActiveByOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default
    )
    {
        return _context.Servers
            .Where(server => server.IsActive && server.OwnerId == ownerId)
            .ToListAsync(cancellationToken);
    }

    public Task<PveServer?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Servers
            .FirstOrDefaultAsync(server => server.Id == id && server.IsActive, cancellationToken);
    }

    public async Task CreateAsync(PveServer server, CancellationToken cancellationToken = default)
    {
        _context.Servers.Add(server);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(PveServer server, CancellationToken cancellationToken = default)
    {
        _context.Servers.Update(server);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
