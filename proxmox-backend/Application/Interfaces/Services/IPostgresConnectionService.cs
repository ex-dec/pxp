using Npgsql;

namespace ProxmoxProvisioner.API.Application.Interfaces.Services;

public interface IPostgresConnectionService
{
    NpgsqlConnection CreateConnection(string? database = null);
}
