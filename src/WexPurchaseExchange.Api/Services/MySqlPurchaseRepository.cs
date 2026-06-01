using MySqlConnector;
using WexPurchaseExchange.Api.Data;
using WexPurchaseExchange.Api.Models;

namespace WexPurchaseExchange.Api.Services;

public sealed class MySqlPurchaseRepository(IDatabaseConnectionFactory connectionFactory) : IPurchaseRepository
{
    public async Task AddAsync(PurchaseTransaction purchase, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO purchase_transactions
                (public_id, description, transaction_date, amount_usd, created_at_utc, created_by_user, modified_at_utc, modified_by_user)
            VALUES
                (@publicId, @description, @transactionDate, @amount, @createdAtUtc, @createdByUser, @modifiedAtUtc, @modifiedByUser);
            """;
        command.Parameters.Add("@publicId", MySqlDbType.VarChar).Value = purchase.PublicId;
        command.Parameters.AddWithValue("@description", purchase.Description);
        command.Parameters.AddWithValue("@transactionDate", purchase.TransactionDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@amount", purchase.Amount);
        command.Parameters.AddWithValue("@createdAtUtc", purchase.CreatedAtUtc.UtcDateTime);
        command.Parameters.Add("@createdByUser", MySqlDbType.VarChar).Value = purchase.CreatedByUser;
        command.Parameters.Add("@modifiedAtUtc", MySqlDbType.DateTime).Value = purchase.ModifiedAtUtc?.UtcDateTime ?? (object)DBNull.Value;
        command.Parameters.Add("@modifiedByUser", MySqlDbType.VarChar).Value = purchase.ModifiedByUser ?? (object)DBNull.Value;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<PurchaseTransaction?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT internal_id, public_id, description, transaction_date, amount_usd, created_at_utc, created_by_user, modified_at_utc, modified_by_user
            FROM purchase_transactions
            WHERE public_id = @publicId;
            """;
        command.Parameters.Add("@publicId", MySqlDbType.VarChar).Value = id;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapPurchase(reader);
    }

    public async Task<IReadOnlyList<PurchaseTransaction>> SearchAsync(
        string? description,
        DateOnly? transactionDate,
        CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(description))
        {
            filters.Add("description LIKE @description");
            command.Parameters.Add("@description", MySqlDbType.VarChar).Value = $"%{description}%";
        }

        if (transactionDate is not null)
        {
            filters.Add("transaction_date = @transactionDate");
            command.Parameters.Add("@transactionDate", MySqlDbType.Date).Value = transactionDate.Value.ToDateTime(TimeOnly.MinValue);
        }

        if (filters.Count == 0)
        {
            return [];
        }

        command.CommandText = $"""
            SELECT internal_id, public_id, description, transaction_date, amount_usd, created_at_utc, created_by_user, modified_at_utc, modified_by_user
            FROM purchase_transactions
            WHERE {string.Join(" AND ", filters)}
            ORDER BY transaction_date DESC, created_at_utc DESC
            LIMIT 50;
            """;

        var purchases = new List<PurchaseTransaction>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            purchases.Add(MapPurchase(reader));
        }

        return purchases;
    }

    public async Task<bool> UpdateAsync(PurchaseTransaction purchase, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE purchase_transactions
            SET description = @description,
                transaction_date = @transactionDate,
                amount_usd = @amount,
                modified_at_utc = @modifiedAtUtc,
                modified_by_user = @modifiedByUser
            WHERE public_id = @publicId;
            """;
        command.Parameters.Add("@publicId", MySqlDbType.VarChar).Value = purchase.PublicId;
        command.Parameters.AddWithValue("@description", purchase.Description);
        command.Parameters.AddWithValue("@transactionDate", purchase.TransactionDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@amount", purchase.Amount);
        command.Parameters.Add("@modifiedAtUtc", MySqlDbType.DateTime).Value = purchase.ModifiedAtUtc?.UtcDateTime ?? (object)DBNull.Value;
        command.Parameters.Add("@modifiedByUser", MySqlDbType.VarChar).Value = purchase.ModifiedByUser ?? (object)DBNull.Value;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM purchase_transactions
            WHERE public_id = @publicId;
            """;
        command.Parameters.Add("@publicId", MySqlDbType.VarChar).Value = id;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static PurchaseTransaction MapPurchase(MySqlDataReader reader)
    {
        var modifiedAtOrdinal = reader.GetOrdinal("modified_at_utc");
        var modifiedByOrdinal = reader.GetOrdinal("modified_by_user");

        return new PurchaseTransaction
        {
            InternalId = reader.GetInt64("internal_id"),
            PublicId = GetRequiredString(reader, "public_id"),
            Description = reader.GetString("description"),
            TransactionDate = DateOnly.FromDateTime(reader.GetDateTime("transaction_date")),
            Amount = reader.GetDecimal("amount_usd"),
            CreatedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("created_at_utc"), DateTimeKind.Utc)),
            CreatedByUser = reader.GetString("created_by_user"),
            ModifiedAtUtc = reader.IsDBNull(modifiedAtOrdinal)
                ? null
                : new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(modifiedAtOrdinal), DateTimeKind.Utc)),
            ModifiedByUser = reader.IsDBNull(modifiedByOrdinal) ? null : reader.GetString(modifiedByOrdinal)
        };
    }

    private static string GetRequiredString(MySqlDataReader reader, string columnName)
    {
        var value = reader.GetValue(reader.GetOrdinal(columnName));
        return value switch
        {
            string text => text,
            Guid guid => guid.ToString(),
            _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)
                ?? throw new InvalidOperationException($"Column {columnName} was null.")
        };
    }
}
