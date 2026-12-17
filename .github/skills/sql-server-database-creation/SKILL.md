---
name: sql-server-database-creation
description: Use when creating, configuring, or changing the ChatApplicationV3 SQL Server database, schema, initialization script, or connection string.
---

# SQL Server Database Creation

## Scope

This skill covers the SQL Server database used by V3:

- Database: `ChatApplicationV3`
- Script: `ChatBackend/V3/Migrations/SqlQuery.sql`
- Runtime connection configuration: `ConnectionStrings:V3Chat`
- Runtime schema setup: `ChatBackend/V3/Persistence/V3Database.cs`

The parallel EF Core implementation uses the same `ChatApplicationV3` database and `ConnectionStrings:V3Chat` as V3. It maps the existing V3 users, conversation, and message tables with EF Core, so both APIs see the same accounts and conversations. It does not modify the V3 ADO.NET implementation.

The Angular V3 client currently uses the EF Core routes under `/api/v3-ef`; the ADO.NET routes remain under `/api/v3`. Both authentication APIs create accounts in the shared `V3Users` table, but each issues a distinct cookie session. Users must sign in separately when switching API variants.

V1 and V2 persistence are separate; do not change their databases or storage behavior as part of V3 database work.

## Database Setup

1. Inspect `SqlQuery.sql` and `V3Database.cs` before changing schema so manual setup and runtime-created schema stay aligned.
2. Run `SqlQuery.sql` in SQL Server Management Studio (SSMS) connected to the intended SQL Server instance. The script creates the database, user table, conversation table, message table, constraints, and indexes.
3. Configure `ConnectionStrings:V3Chat` to target that same SQL Server instance and database. Example for the default local instance:

   ```text
   Server=localhost;Database=ChatApplicationV3;Integrated Security=True;Encrypt=True
   ```

   For a named instance such as SQL Server Express, use its actual instance name, for example `Server=localhost\SQLEXPRESS`. JSON configuration requires escaping the backslash as `\\`. For local development only, `TrustServerCertificate=True` may be needed when using an untrusted local certificate; production should use a trusted certificate.
4. Keep SQL authentication passwords and other secrets out of committed configuration. Use environment-specific configuration, environment variables, or .NET user secrets.
5. Verify the app can connect using the configured identity and that the schema exists in the same database/instance where the script ran.

## Schema and Migrations

- Keep the SQL Server creation script and runtime schema definitions synchronized.
- Make scripts safe to re-run using SQL Server catalog checks; do not use SQLite syntax such as `IF NOT EXISTS` for tables, `PRAGMA`, `LIMIT`, or `$parameter` placeholders.
- Use parameterized `Microsoft.Data.SqlClient` commands for application data access.
- Add a new numbered SQL Server migration for deployed schema changes. Never rewrite historical migrations.
- `001_InitialV3.sql` and `002_AuthenticationAndConversationOwners.sql` are historical SQLite migrations. Do not execute them against SQL Server.
- Keep user ownership enforced by `V3Conversations.UserId` and its foreign key to `V3Users`.

## User Data and Security

- `dbo.V3Users.PasswordHash` stores ASP.NET Core Identity password hashes, never plaintext passwords.
- Do not insert user-supplied passwords or reusable password hashes into SQL scripts or source control. Create accounts through `/api/v3/auth/register`, which applies the app's password policy and hashing.
- `/api/v3-ef/auth/register` uses the EF Core implementation and the same user table; it applies the same DTO validation and password hashing.
- Do not log or expose password hashes, connection strings, credentials, or conversation content.

## Verification

- Run the creation script against a development SQL Server instance and confirm that all expected tables, constraints, and indexes exist.
- Verify `V3Chat` points at that exact server and database.
- Build `ChatBackend` and exercise registration/login plus conversation create/list/load/delete through both `/api/v3` and `/api/v3-ef`; confirm the account/data are shared while the cookie sessions remain separate.
