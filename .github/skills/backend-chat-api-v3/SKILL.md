---
name: backend-chat-api-v3
description: Use for V3 ASP.NET Core chat features and fixes involving the ADO.NET and EF Core SQL Server APIs, authentication, streamed replies, caching, retry, and migrations.
---

# V3 Backend Chat API

## Structure
- `ChatBackend/V3/Controllers/V3ConversationsController.cs`: V3 CRUD and streaming/retry endpoints.
- `ChatBackend/V3/Controllers/V3AuthenticationController.cs`: account registration, login, session, CSRF-token, and logout endpoints.
- `ChatBackend/V3/Services/` or `ChatBackend/V2/Services/V2ChatService.cs`: V3 reuses the existing OpenAI streaming service without changing V1/V2 implementations.
- `ChatBackend/V3/Persistence/V3Database.cs`, `V3AuthStore.cs`, and `V3ConversationStore.cs`: shared SQL Server connections, user accounts, and user-owned conversations/cache.
- `ChatBackend/V3/Models/`: V3 auth, conversation, message, summary, and request DTOs.
- `ChatBackend/V3/Migrations/001_InitialV3.sql` and `002_AuthenticationAndConversationOwners.sql`: historical SQLite migrations; do not apply them to SQL Server.
- `ChatBackend/V3/Migrations/SqlQuery.sql`: SQL Server database and table creation script.
- `ChatBackend/V3/V3ServiceCollectionExtensions.cs`: V3-only dependency registration.
- `ChatBackend/V3Ef/`: independent EF Core controllers, stores, SQL Server mappings, and antiforgery filter for `/api/v3-ef`.
- `ChatBackend/V3Ef/V3EfAuthenticationDefaults.cs`: separate EF Core cookie scheme.
- `ChatBackend/Program.cs`: calls `AddV3Chat`; controller discovery remains shared.
- V3 runtime persistence uses SQL Server configured by the `V3Chat` connection string.

The Angular V3 client currently targets `/api/v3-ef`. The ADO.NET API remains at `/api/v3`; both variants map to the same `ChatApplicationV3` user, conversation, and message tables. Preserve the ADO.NET implementation when changing EF Core code and vice versa unless the requested behavior explicitly spans both.

## API Contract
- Conversation CRUD/stream routes exist under both `/api/v3/conversations` and `/api/v3-ef/conversations`.
- Auth routes exist under both `/api/v3/auth` and `/api/v3-ef/auth`: `GET /csrf`, `POST /register`, `POST /login`, `GET /me`, and `POST /logout`.

Stream events are `data:` JSON objects containing `delta`, `done`, or a safe `error` message.

## Responsibilities
- Keep V3 controller, DTOs, models, store, and registration independent of V1 and V2.
- Use password hashing and an HttpOnly, SameSite cookie session; protect V3 conversation endpoints with authorization and mutation endpoints with antiforgery validation.
- Derive the conversation owner exclusively from the authenticated NameIdentifier claim. Scope every SQL operation and server cache key by that owner.
- Keep account email and password hashes out of API responses and logs; return generic login failures.
- Configure credentialed CORS only for explicit `AllowedOrigins`; require secure cookies outside development.
- Preserve V1 `/api/chat` and V2 `/api/v2/conversations`.
- Use the existing bound `OpenAIOptions`.
- Use async/await, cancellation tokens, and parameterized SQL Server commands.
- Keep EF Core entity mappings aligned with the existing SQL Server tables; do not introduce a separate EF database or migrations that diverge from the shared schema.
- Keep the ADO.NET cookie and EF Core `V3EfCookie` scheme separate. Accounts are shared, but users must sign in separately to establish each API session.
- Forward cancellation to the provider and persist partial output for retry.
- Successful streams persist the complete assistant message before emitting `done`.
- Failed or cancelled streams persist partial content only when present.
- Retry removes the retained partial assistant reply and streams against the saved user message without appending it again.
- Update conversation activity timestamps for sent/retried messages.
- Renaming must not update `UpdatedAtUtc` or change recent activity ordering.
- Cache loaded conversations by user ID and conversation ID; evict or replace cache entries after mutations.
- Keep database files and conversation content out of source control.
- Return safe stream errors; never expose API keys, authorization headers, or raw provider payloads.

## Database Migration
The `001_InitialV3.sql` and `002_AuthenticationAndConversationOwners.sql` files are historical SQLite migrations and must not be run against SQL Server.

Create the SQL Server database with `ChatBackend/V3/Migrations/SqlQuery.sql`, then configure its connection string (keep credentials out of source control):
```json
"ConnectionStrings": {
  "V3Chat": "Server=localhost;Database=ChatApplicationV3;Integrated Security=True;Encrypt=True"
}
```

For local development with an untrusted SQL Server certificate, `appsettings.Development.json` enables `TrustServerCertificate=True`; use a trusted certificate in production. The V3 database service creates missing tables and indexes at runtime. Apply equivalent SQL against deployed databases; for schema changes, add a numbered SQL Server migration and never rewrite historical migration SQL. Legacy conversations with no owner remain unassigned and are not exposed to new accounts.

## Run, Build, and Test
```powershell
cd "e:\My projects\ChatApplication\ChatBackend"
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_OPENAI_API_KEY"
dotnet run
dotnet build
```

## Workflow
1. Reproduce the issue on the affected `/api/v3` or `/api/v3-ef` endpoint.
2. Locate the V3 controller, store, model, or migration responsible.
3. Preserve V1 and V2 behavior and contracts.
4. Exercise CRUD and stream/retry endpoints.
5. Run `dotnet build`.

## Checklist
- Empty messages and missing conversations return appropriate client errors.
- Stream output persists completely before `done`.
- Cancellation and provider failures retain only partial assistant output.
- Retry never duplicates the saved user message.
- SQL Server writes are parameterized and database failures are surfaced in both implementations.
- Anonymous requests receive 401 for V3 conversations; users cannot read or mutate another account's conversation IDs.
- Account creation enforces a 12-character minimum password and stores only a password hash.
- Cache entries remain synchronized after mutations.
- No credentials, titles, prompt content, or raw provider errors are exposed.

## Change Summary Template
- Area:
- Changed:
- Verified:
