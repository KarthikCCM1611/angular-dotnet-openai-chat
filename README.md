# Angular .NET OpenAI Chat

A full-stack chat application with an Angular 21 frontend and an ASP.NET Core 10 backend. V1 is the default lightweight chat, V2 adds saved conversations and streamed replies, and V3 adds authenticated, SQL Server-backed conversations with streaming and browser voice input. All versions use the configured OpenAI Chat Completions API.

## V1, V2, and V3

| Version | UI route | API | Conversation behavior |
| --- | --- | --- | --- |
| V1 | `/` | `POST /api/chat` | Sends the current prompt and in-memory conversation history and displays the completed reply. Conversations are not saved by the backend. |
| V2 | `/v2` | `/api/v2/conversations` | Saves conversations locally, streams replies, and supports create, select, rename, delete, retry, and stop. |
| V3 | `/v3` | `/api/v3-ef/conversations` (EF Core; used by the UI) and `/api/v3/conversations` (ADO.NET) | Authenticated saved conversations, streamed replies, retry/stop, and SQL Server persistence. Both APIs share the V3 tables and accounts. |

The shared navigation switches among V1, V2, and V3; `/` remains the default route.

### V1

V1 keeps the conversation history in the chat UI and sends it with each prompt to `POST /api/chat`. The API returns a complete response rather than streaming tokens. V1 does not use V2's saved-conversation store or conversation endpoints.

### V2

V2 starts in a blank new-chat state. Sending the first prompt creates a saved conversation and uses that prompt for its initial title. Conversations can be selected, reloaded, renamed, and deleted. New message activity moves a conversation to the top of the list; renaming does not change its position.

Assistant replies stream to the UI using server-sent events. V2 also supports retrying an incomplete response without duplicating the user message, stopping generation, and client/server conversation-detail caching.

V2 API endpoints:

- `GET /api/v2/conversations` — list conversations.
- `POST /api/v2/conversations` — create an empty conversation.
- `GET /api/v2/conversations/{id}` — load a conversation and its messages.
- `PUT /api/v2/conversations/{id}` — rename a conversation.
- `DELETE /api/v2/conversations/{id}` — delete a conversation.
- `POST /api/v2/conversations/{id}/messages/stream` — add a user message and stream the assistant reply.
- `POST /api/v2/conversations/{id}/messages/retry/stream` — retry the last incomplete message.

V2 conversation data is stored in `ChatBackend/Data/v2-conversations.json`, which is excluded from source control. This local JSON store is intended for a trusted, single local instance, not multi-instance production use. V2 has no authentication or authorization; do not expose its API publicly.

### V3

V3 mirrors the V2 conversation experience: create, list, select, reload, rename, delete, stream, retry incomplete replies, stop generation, and cache conversation details. `/v3` requires a V3 account; use `/register` or `/login`. Login and registration provide field-level validation, and supported browsers can dictate speech into the editable prompt without automatically sending it.

The current Angular V3 client uses the EF Core API at `/api/v3-ef`. The independent ADO.NET API remains available at `/api/v3`. Both use the `ChatApplicationV3` SQL Server database and share the `V3Users`, `V3Conversations`, and `V3ConversationMessages` tables. They use distinct authentication cookies, so sign in separately when switching API variants.

Conversation endpoints are the same under either prefix (`/api/v3-ef/conversations` or `/api/v3/conversations`):

- `GET /conversations` — list the signed-in user's conversations.
- `POST /conversations` — create a conversation.
- `GET /conversations/{id}` — load a conversation and messages.
- `PUT /conversations/{id}` — rename a conversation.
- `DELETE /conversations/{id}` — delete a conversation.
- `POST /conversations/{id}/messages/stream` — append a prompt and stream the reply.
- `POST /conversations/{id}/messages/retry/stream` — retry the incomplete message.

Authentication endpoints are under `/auth` for each API prefix: `GET csrf`, `POST register`, `POST login`, `GET me`, and `POST logout`. Mutations use antiforgery protection, and conversation access is scoped to the authenticated user.

Create the SQL Server schema with `ChatBackend/V3/Migrations/SqlQuery.sql`; configure `ConnectionStrings:V3Chat` for the same database. The numbered `001` and `002` scripts are historical SQLite migrations and must not be run on SQL Server. Conversation data is sensitive and remains in SQL Server, not source control. Browser voice recognition requires browser support and microphone permission; the browser's speech service may process the audio.

## Requirements

- .NET 10 SDK
- Node.js 20 or later and npm
- An OpenAI API key with access to the configured model

## Configure the OpenAI API key

Keep the API key out of source-controlled files. From the `ChatBackend` directory, configure it with .NET user-secrets:

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_OPENAI_API_KEY"
```

Alternatively, set the `OpenAI__ApiKey` environment variable. The checked-in `ChatBackend/appsettings.json` leaves `OpenAI:ApiKey` empty. If a key has been exposed, revoke it and create a replacement.

## Run locally

Start the backend in one terminal:

```powershell
cd "ChatBackend"
dotnet run
```

The provided HTTP launch profile listens at `http://localhost:5296`.

Start the frontend in another terminal:

```powershell
cd "ChatUI"
npm install
npm start
```

Open [http://localhost:4200](http://localhost:4200) for V1, [http://localhost:4200/v2](http://localhost:4200/v2) for V2, or [http://localhost:4200/v3](http://localhost:4200/v3) for V3.

## API documentation, build, and tests

In Development, open Swagger UI at [http://localhost:5296/swagger](http://localhost:5296/swagger). To try V1, expand `POST /api/Chat` and submit:

```json
{
  "message": "Hello",
  "history": []
}
```

The OpenAPI document is available at [http://localhost:5296/openapi/v1.json](http://localhost:5296/openapi/v1.json).

Build and test the projects:

```powershell
cd "ChatBackend"
dotnet build

cd "..\ChatUI"
npm run build
npm test
```

## Audit logs and privacy

The backend writes daily logs to `ChatBackend/Logs/chat-log-yyyy-MM-dd.txt` using the current IST date. V1 logs AI request outcomes and diagnostic details. V2 logs API operation metadata, conversation read/cache sources, and generation prompts, assistant output, and token usage when provided by the API. Treat logs as sensitive; do not log credentials or expose provider errors.

Logs and saved V2 conversations can contain sensitive data. Restrict access to them and delete them when no longer needed. The log and conversation data directories are excluded from Git. Never put API keys or other credentials in logs or source files.

## Copilot customization

- `.github/agents/chat-app-engineer.agent.md`: custom agent for the V1 chat application.
- `.github/skills/frontend-chat-ui/SKILL.md`: V1 Angular UI maintenance skill.
- `.github/skills/backend-chat-api/SKILL.md`: V1 ASP.NET Core API maintenance skill.
- `.github/agents/chat-app-engineer-v2.agent.md`: V2-only full-stack maintenance agent.
- `.github/skills/frontend-chat-ui-v2/SKILL.md`: V2 Angular streaming and conversation UI skill.
- `.github/skills/backend-chat-api-v2/SKILL.md`: V2 API, streaming, and persistence skill.
- `.github/agents/chat-app-engineer-v3.agent.md`: V3-only full-stack maintenance agent.
- `.github/skills/frontend-chat-ui-v3/SKILL.md`: V3 Angular auth, SQL-backed conversation, streaming, and voice UI skill.
- `.github/skills/backend-chat-api-v3/SKILL.md`: V3 ADO.NET and EF Core API, SQL Server persistence, caching, and migration skill.
- `.github/skills/sql-server-database-creation/SKILL.md`: V3 SQL Server database and schema setup skill.

V2 customization is version-specific and preserves the V1 flow.

## Roadmap

See [docs/ROADMAP.md](docs/ROADMAP.md) for the V1, V2, and V3 milestones.
