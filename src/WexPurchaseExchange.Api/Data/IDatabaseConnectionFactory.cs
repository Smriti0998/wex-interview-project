using MySqlConnector;

namespace WexPurchaseExchange.Api.Data;

public interface IDatabaseConnectionFactory
{
    Task<MySqlConnection> OpenConnectionAsync(CancellationToken cancellationToken);
}
