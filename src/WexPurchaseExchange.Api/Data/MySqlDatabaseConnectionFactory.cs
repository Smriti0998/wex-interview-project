using MySqlConnector;

namespace WexPurchaseExchange.Api.Data;

public sealed class MySqlDatabaseConnectionFactory(IConfiguration configuration) : IDatabaseConnectionFactory
{
    public async Task<MySqlConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Purchases")
            ?? throw new InvalidOperationException("Missing database connection string.");

        var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
