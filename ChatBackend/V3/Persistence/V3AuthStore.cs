using ChatBackend.V3.Models;
using Microsoft.Data.SqlClient;

namespace ChatBackend.V3.Persistence;

public sealed class V3AuthStore(V3Database database)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<V3AuthUser?> FindByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT Id, Email, NormalizedEmail, PasswordHash
                FROM dbo.V3Users
                WHERE NormalizedEmail = @email;
                """;
            command.Parameters.AddWithValue("@email", normalizedEmail);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken)
                ? new V3AuthUser(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3))
                : null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> CreateAsync(V3AuthUser user, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO dbo.V3Users (Id, Email, NormalizedEmail, PasswordHash)
                VALUES (@id, @email, @normalizedEmail, @passwordHash);
                """;
            command.Parameters.AddWithValue("@id", user.Id);
            command.Parameters.AddWithValue("@email", user.Email);
            command.Parameters.AddWithValue("@normalizedEmail", user.NormalizedEmail);
            command.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
                return true;
            }
            catch (SqlException exception) when (exception.Number is 2601 or 2627)
            {
                return false;
            }
        }
        finally
        {
            _gate.Release();
        }
    }
}
