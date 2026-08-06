using System.Data;
using Microsoft.Data.SqlClient;

namespace SimpleBankingAPI_V2.Data;

public interface IDbConnectionFactory
{
    Task <IDbConnection> CreateConnectionAsync ( CancellationToken cancellationToken = default);
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("BankingV2Connection")
                            ?? throw new InvalidOperationException("Missing connection string");
    }
    
 
    public async Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}