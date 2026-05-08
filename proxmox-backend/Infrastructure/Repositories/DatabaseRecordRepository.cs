using Microsoft.EntityFrameworkCore;
using ProxmoxProvisioner.API.Application.Interfaces.Repositories;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Infrastructure.DataContext;

namespace ProxmoxProvisioner.API.Infrastructure.Repositories;

public class DatabaseRecordRepository : IDatabaseRecordRepository
{
    private readonly ApplicationDbContext _context;

    public DatabaseRecordRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<DatabaseRecord>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return _context.Databases
            .Where(db => db.IsActive)
            .Include(db => db.Owner)
            .ToListAsync(cancellationToken);
    }

    public Task<DatabaseRecord?> GetActiveByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return _context.Databases
            .Include(db => db.Owner)
            .FirstOrDefaultAsync(db => db.Name == name && db.IsActive, cancellationToken);
    }

    public Task<List<DatabaseRecord>> GetActiveByOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        return _context.Databases
            .Where(db => db.IsActive && db.OwnerId == ownerId)
            .Include(db => db.Owner)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(DatabaseRecord record, CancellationToken cancellationToken = default)
    {
        _context.Databases.Add(record);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(string name, string deletedBy, CancellationToken cancellationToken = default)
    {
        var record = await _context.Databases
            .FirstOrDefaultAsync(db => db.Name == name && db.IsActive, cancellationToken);

        if (record is null) return;

        record.IsActive = false;
        record.DeletedDate = DateTimeOffset.UtcNow;
        record.DeletedBy = deletedBy;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
