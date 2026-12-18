using System.Data;
using ArumBank.Application.Options;
using ArumBank.Domain.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ArumBank.Infrastructure.Persistence;

public sealed class SqlConnectionFactory(IOptions<DatabaseSettings> dbOptions) : ISqlConnectionFactory
{
    private readonly string _connectionString = dbOptions.Value.BankingDb;

    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        return conn;
    }
}
