namespace WexPurchaseExchange.Api.Data;

public sealed class MySqlDatabaseInitializer(IDatabaseConnectionFactory connectionFactory) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS purchase_transactions (
                internal_id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
                public_id CHAR(36) NOT NULL,
                description VARCHAR(50) NOT NULL,
                transaction_date DATE NOT NULL,
                amount_usd DECIMAL(18, 2) NOT NULL,
                created_at_utc DATETIME(6) NOT NULL,
                created_by_user VARCHAR(100) NOT NULL,
                modified_at_utc DATETIME(6) NULL,
                modified_by_user VARCHAR(100) NULL,
                UNIQUE INDEX ux_purchase_transactions_public_id (public_id),
                INDEX ix_purchase_transactions_transaction_date (transaction_date)
            );
            """, cancellationToken);

        await MigrateLegacyIdentifierSchemaAsync(connection, cancellationToken);
        await EnsureAmountUsdColumnAsync(connection, cancellationToken);
        await EnsureAuditColumnsAsync(connection, cancellationToken);
    }

    private static async Task MigrateLegacyIdentifierSchemaAsync(
        MySqlConnector.MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        var hasLegacyId = await ColumnExistsAsync(connection, "id", cancellationToken);
        var hasPublicId = await ColumnExistsAsync(connection, "public_id", cancellationToken);
        var hasInternalId = await ColumnExistsAsync(connection, "internal_id", cancellationToken);

        if (hasLegacyId && !hasPublicId)
        {
            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                CHANGE COLUMN id public_id CHAR(36) NOT NULL;
                """, cancellationToken);
            hasPublicId = true;
        }

        if (hasPublicId && !await IndexExistsAsync(connection, "ux_purchase_transactions_public_id", cancellationToken))
        {
            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                ADD UNIQUE INDEX ux_purchase_transactions_public_id (public_id);
                """, cancellationToken);
        }

        if (!hasInternalId)
        {
            if (await PrimaryKeyExistsAsync(connection, cancellationToken))
            {
                await ExecuteAsync(connection, "ALTER TABLE purchase_transactions DROP PRIMARY KEY;", cancellationToken);
            }

            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                ADD COLUMN internal_id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY FIRST;
                """, cancellationToken);
        }
    }

    private static async Task EnsureAmountUsdColumnAsync(
        MySqlConnector.MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        var hasAmount = await ColumnExistsAsync(connection, "amount", cancellationToken);
        var hasAmountUsd = await ColumnExistsAsync(connection, "amount_usd", cancellationToken);

        if (hasAmount && !hasAmountUsd)
        {
            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                CHANGE COLUMN amount amount_usd DECIMAL(18, 2) NOT NULL;
                """, cancellationToken);
        }
    }

    private static async Task EnsureAuditColumnsAsync(
        MySqlConnector.MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        if (!await ColumnExistsAsync(connection, "created_by_user", cancellationToken))
        {
            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                ADD COLUMN created_by_user VARCHAR(100) NOT NULL DEFAULT 'system' AFTER created_at_utc;
                """, cancellationToken);

            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                ALTER COLUMN created_by_user DROP DEFAULT;
                """, cancellationToken);
        }

        if (!await ColumnExistsAsync(connection, "modified_at_utc", cancellationToken))
        {
            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                ADD COLUMN modified_at_utc DATETIME(6) NULL AFTER created_by_user;
                """, cancellationToken);
        }

        if (!await ColumnExistsAsync(connection, "modified_by_user", cancellationToken))
        {
            await ExecuteAsync(connection, """
                ALTER TABLE purchase_transactions
                ADD COLUMN modified_by_user VARCHAR(100) NULL AFTER modified_at_utc;
                """, cancellationToken);
        }
    }

    private static async Task<bool> ColumnExistsAsync(
        MySqlConnector.MySqlConnection connection,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
                AND TABLE_NAME = 'purchase_transactions'
                AND COLUMN_NAME = @columnName;
            """;
        command.Parameters.AddWithValue("@columnName", columnName);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<bool> IndexExistsAsync(
        MySqlConnector.MySqlConnection connection,
        string indexName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM INFORMATION_SCHEMA.STATISTICS
            WHERE TABLE_SCHEMA = DATABASE()
                AND TABLE_NAME = 'purchase_transactions'
                AND INDEX_NAME = @indexName;
            """;
        command.Parameters.AddWithValue("@indexName", indexName);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<bool> PrimaryKeyExistsAsync(
        MySqlConnector.MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM INFORMATION_SCHEMA.STATISTICS
            WHERE TABLE_SCHEMA = DATABASE()
                AND TABLE_NAME = 'purchase_transactions'
                AND INDEX_NAME = 'PRIMARY';
            """;
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture) > 0;
    }

    private static async Task ExecuteAsync(
        MySqlConnector.MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
