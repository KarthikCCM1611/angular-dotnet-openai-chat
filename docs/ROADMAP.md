# Chat Application Roadmap

## V1 - Basic Chat
- Angular chat interface with conversation history in component state.
- ASP.NET Core controller and service calling the OpenAI Chat Completions API.
- CORS, configuration, secret setup, logging, loading, and error states.

## V2 - Streaming and Persistence
- Implemented in a separate Angular `/v2` route and `/api/v2/conversations` API; the V1 chat route, request contract, component, service, controller, and service remain unchanged.
- Stream assistant responses to the UI using server-sent events.
- Persist V2 conversations and messages in the local, Git-ignored `ChatBackend/Data/v2-conversations.json` file.
- Support creating, selecting, reloading, renaming, and deleting conversations.
- Allow the first prompt to create a conversation automatically and derive its initial title from the prompt.
- Open V2 in a blank new-chat state without automatically selecting a saved conversation.
- Cache conversation details on the client and server, keeping cached values synchronized with conversation changes.
- Write V2 generation prompts, assistant output, and provider token usage to the Git-ignored daily audit log.
- Audit every V2 API operation with its outcome and status in the Git-ignored daily audit log.
- Order conversations by recent message activity; renaming a conversation does not affect its position.
- Support retrying an incomplete response and stopping generation; partial replies are retained so users can retry.
- V2 has no authentication and is intended for trusted local development only.

## V3 - Production Hardening
- Implemented in a separate Angular `/v3` route with ADO.NET `/api/v3` and EF Core `/api/v3-ef` APIs while keeping V1 and V2 unchanged. The Angular client currently targets the EF Core API.
- V3 account creation and email/password sign-in use server-validated, HttpOnly cookie sessions; login and registration show accessible field-level validation. The Angular `/v3` route redirects unauthenticated visitors to `/login`.
- Store password hashes, user accounts, and conversation ownership in SQL Server. Every V3 conversation query and server cache entry is scoped to the authenticated user; existing unowned conversations are not assigned to a new account.
- Protect cookie-authenticated mutations with antiforgery tokens. Configure `AllowedOrigins` for the deployed Angular origin and serve production traffic over HTTPS.
- Allow V3 users to dictate an editable prompt through browser speech recognition before sending.
- Create the SQL Server database with `V3/Migrations/SqlQuery.sql`; the V3 database service also creates missing tables and indexes at runtime.
- The numbered `001` and `002` migration scripts are historical SQLite SQL and are not for SQL Server.
- Mirror V2 create, select, reload, rename, delete, streamed replies, retry, stop, partial-reply, and cache behavior.
- Store V3 conversations and messages in SQL Server using the `V3Chat` connection string; provide SQL Server credentials through environment-specific configuration or user secrets.
- The EF Core implementation at `/api/v3-ef` maps the same `ChatApplicationV3` database tables as the ADO.NET implementation. They share accounts and conversations but issue separate authentication cookies; the EF implementation does not modify the ADO.NET implementation.

- Add rate limiting, request budgets, connection resilience, database migration tooling, and secrets provisioning.
- Add health checks, monitoring, telemetry, structured tracing, and deployment configuration.
