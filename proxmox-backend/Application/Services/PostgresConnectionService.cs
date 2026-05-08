using Microsoft.Extensions.Options;
using Npgsql;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Application.Services;

public class PostgresConnectionService : IPostgresConnectionService
{
    private readonly PostgresManagementSettings _settings;

    public PostgresConnectionService(IOptions<PostgresManagementSettings> settings)
    {
        _settings = settings.Value;
    }

    public NpgsqlConnection CreateConnection(string? database = null)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = _settings.Host,
            Port = _settings.Port,
            Username = _settings.Username,
            Password = _settings.Password,
            Database = database ?? "postgres",
            SslMode = Enum.TryParse<SslMode>(_settings.SslMode, out var sslMode) ? sslMode : SslMode.Prefer
        };

        return new NpgsqlConnection(builder.ConnectionString);
    }
}
