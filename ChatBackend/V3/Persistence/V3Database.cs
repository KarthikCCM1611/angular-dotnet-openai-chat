using Microsoft.Data.SqlClient;

namespace ChatBackend.V3.Persistence;

public sealed class V3Database
{
    private readonly string _connectionString;
    private readonly SemaphoreSlim _schemaGate = new(1, 1);
    private bool _schemaReady;

    public V3Database(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("V3Chat")
            ?? throw new InvalidOperationException(
                "The ConnectionStrings:V3Chat SQL Server connection string is required.");
    }

    public async Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    public async Task EnsureSchemaAsync(CancellationToken cancellationToken)
    {
        if (_schemaReady)
        {
            return;
        }

        await _schemaGate.WaitAsync(cancellationToken);
        try
        {
            if (_schemaReady)
            {
                return;
            }

            await using var connection = await OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                IF OBJECT_ID(N'dbo.V3Users', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.V3Users (
                        Id NVARCHAR(64) NOT NULL,
                        Email NVARCHAR(256) NOT NULL,
                        NormalizedEmail NVARCHAR(256) NOT NULL,
                        PasswordHash NVARCHAR(MAX) NOT NULL,
                        CreatedAtUtc DATETIME2 NOT NULL
                            CONSTRAINT DF_V3Users_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
                        CONSTRAINT PK_V3Users PRIMARY KEY (Id),
                        CONSTRAINT UQ_V3Users_NormalizedEmail UNIQUE (NormalizedEmail)
                    );
                END;

                IF OBJECT_ID(N'dbo.V3Conversations', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.V3Conversations (
                        Id NVARCHAR(64) NOT NULL,
                        UserId NVARCHAR(64) NOT NULL,
                        Title NVARCHAR(500) NOT NULL,
                        CreatedAtUtc DATETIME2 NOT NULL,
                        UpdatedAtUtc DATETIME2 NOT NULL,
                        CONSTRAINT PK_V3Conversations PRIMARY KEY (Id),
                        CONSTRAINT FK_V3Conversations_V3Users
                            FOREIGN KEY (UserId) REFERENCES dbo.V3Users(Id) ON DELETE CASCADE
                    );
                END;

                IF OBJECT_ID(N'dbo.V3ConversationMessages', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.V3ConversationMessages (
                        Id INT IDENTITY(1,1) NOT NULL,
                        ConversationId NVARCHAR(64) NOT NULL,
                        Role NVARCHAR(20) NOT NULL,
                        Content NVARCHAR(MAX) NOT NULL,
                        CreatedAtUtc DATETIME2 NOT NULL,
                        IsPartial BIT NOT NULL
                            CONSTRAINT DF_V3ConversationMessages_IsPartial DEFAULT (0),
                        CONSTRAINT PK_V3ConversationMessages PRIMARY KEY (Id),
                        CONSTRAINT CK_V3ConversationMessages_Role
                            CHECK (Role IN ('user', 'assistant')),
                        CONSTRAINT FK_V3ConversationMessages_V3Conversations
                            FOREIGN KEY (ConversationId)
                            REFERENCES dbo.V3Conversations(Id)
                            ON DELETE CASCADE
                    );
                END;

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE object_id = OBJECT_ID(N'dbo.V3ConversationMessages')
                      AND name = N'IX_V3ConversationMessages_ConversationId'
                )
                    CREATE INDEX IX_V3ConversationMessages_ConversationId
                        ON dbo.V3ConversationMessages(ConversationId);

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE object_id = OBJECT_ID(N'dbo.V3Conversations')
                      AND name = N'IX_V3Conversations_UserId_UpdatedAtUtc'
                )
                    CREATE INDEX IX_V3Conversations_UserId_UpdatedAtUtc
                        ON dbo.V3Conversations(UserId, UpdatedAtUtc DESC);
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);
            _schemaReady = true;
        }
        finally
        {
            _schemaGate.Release();
        }
    }
}
