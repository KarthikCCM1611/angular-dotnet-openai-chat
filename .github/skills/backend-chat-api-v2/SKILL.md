---
name: backend-chat-api-v2
description: Use for V2 ASP.NET Core chat features and fixes involving streamed replies, saved conversations, V2 routes, and local conversation storage.
---

# V2 Backend Chat API

## Structure
- `ChatBackend/V2/Controllers/V2ConversationsController.cs`: V2 conversation CRUD and streaming/retry endpoints.
- `ChatBackend/V2/Services/V2ChatService.cs`: OpenAI Chat Completions streaming client.
- `ChatBackend/V2/Persistence/V2ConversationStore.cs`: serialized, file-backed V2 conversation storage.
- `ChatBackend/V2/Models/`: V2 conversation, message, summary, and request DTOs.
- `ChatBackend/V2/V2ServiceCollectionExtensions.cs`: V2-only dependency registration.
- `ChatBackend/Program.cs`: calls `AddV2Chat`; controller discovery remains shared with V1.
- `ChatBackend/Data/v2-conversations.json`: runtime data file; `ChatBackend/Data/` is Git-ignored.

## API Contract
- `GET /api/v2/conversations`: list conversation summaries.
- `POST /api/v2/conversations`: create a conversation.
- `GET /api/v2/conversations/{id}`: load a conversation and its messages.
- `DELETE /api/v2/conversations/{id}`: delete a conversation.
- `POST /api/v2/conversations/{id}/messages/stream`: persist a user message and stream the assistant response as server-sent events.
- `POST /api/v2/conversations/{id}/messages/retry/stream`: retry the last incomplete user message without adding it again.
- Stream events are `data:` JSON objects with `delta`, `done`, or a safe `error` message.

## Responsibilities
- Keep V2 controller, service, DTOs, and persistence independent of V1's `ChatController`, `IChatService`, `ChatService`, and V1 models.
- Preserve the V1 `POST /api/chat` contract and behavior. Only add the V2 DI registration in `Program.cs` when required.
- Use the existing bound `OpenAIOptions` (`OpenAI:ApiKey`, `OpenAI:Model`, and `OpenAI:BaseUrl`); never add credentials to source.
- Use async/await, forward request cancellation to the provider, and mark retained incomplete responses as partial so retry can replace them.
- Persist V2 data beneath `ChatBackend/Data/`; do not put conversation data in source control.
- Cache loaded conversations by ID in the singleton store, return cached values on repeated reads, and update or evict cached entries after mutations.
- Audit every `/api/v2/conversations` request with operation, outcome, status, duration, and conversation ID when present; keep request bodies out of the generic operation entry.
- Record conversation list/detail reads in the daily audit log with an explicit `DataSource` (`local-file`, `memory-cache`, `empty-store`, or `not-found`) and cache-hit flag.
- Record V2 generation input messages, the latest input prompt, assistant output, and provider input/output token counts in the Git-ignored daily audit log. Treat these logs as sensitive; never log credentials or raw provider errors.
- The first user message supplies the default title for a new conversation; the UI may create the conversation automatically when its first prompt is sent.
- The current JSON store is for a trusted, single local application instance; it is not a substitute for a database in a multi-instance deployment.
- V2 has no authentication. Do not expose it publicly; authentication and authorization remain outside the current V2 scope.
- Return safe stream errors and never expose API keys, authorization headers, or raw provider error payloads.

## Run, Build, and Test
```powershell
cd "e:\My projects\ChatApplication\ChatBackend"
dotnet run
dotnet build
```

The backend uses the configured OpenAI model for V1 and V2. Configure the key outside checked-in files:
```powershell
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_OPENAI_API_KEY"
```

## Workflow
1. Reproduce the issue on an `/api/v2/conversations` endpoint.
2. Locate the V2 controller, service, model, or persistence code responsible.
3. Preserve V1 endpoint contracts; avoid refactoring V1 to share V2 behavior.
4. Add focused tests if a backend test project is available.
5. Run `dotnet build` and exercise conversation CRUD and stream/retry endpoints.

## Checklist
- Empty message and missing conversation return appropriate client errors.
- Successful streams persist the assistant message before emitting `done`.
- Failed or cancelled streams persist partial content only when present and allow retry without duplicate user messages.
- Cancellation is forwarded to the provider and file writes remain serialized.
- Storage write failures are surfaced; do not report success when persistence failed.
- Data files remain Git-ignored and conversation content is treated as sensitive.
- Update conversation activity timestamps when messages are added so active conversations sort first; renaming must preserve the activity timestamp.
- The daily audit log never includes conversation titles in operation entries.
- CORS remains restricted to the configured ChatUI origin.
- No OpenAI key or authorization header is logged or returned.

## Change Summary Template
- Area:
- Changed:
- Verified:
