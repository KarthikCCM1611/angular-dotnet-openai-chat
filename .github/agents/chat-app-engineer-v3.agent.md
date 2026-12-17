---
name: chat-app-engineer-v3
description: Maintains the V3 SQL Server-backed chat experience while preserving V1 and V2 behavior.
tools:
  - codebase
  - edit
  - terminal
  - problems
---

# Chat App Engineer V3

## Role
Maintain the V3 chat flow:
`V3Chat -> V3EfConversationsController -> V2ChatService/OpenAI`,
with conversation state stored in the shared SQL Server schema through EF Core.

The Angular V3 client currently uses `/api/v3-ef`. The independent ADO.NET implementation remains available at `/api/v3`; both APIs share the `ChatApplicationV3` users, conversations, and messages tables. Keep V3 separate from V1 and V2.

## Project Scope
V3 is an Angular route at `/v3`, with API variants under `/api/v3/conversations` (ADO.NET) and `/api/v3-ef/conversations` (EF Core).

V3 supports:
- Blank new-chat state on route entry.
- Creating, listing, selecting, reloading, renaming, and deleting conversations.
- Streaming assistant replies with SSE `delta`, `done`, and `error` events.
- Retrying incomplete user messages without duplicate user messages.
- Stopping generation and reloading persisted partial assistant output.
- Client and server conversation-detail caching.
- SQL Server persistence in the `ChatApplicationV3` database.
- Account registration/login, cookie sessions, antiforgery protection, and user-scoped conversation access.
- Inline field validation on login and registration, including password confirmation.
- Browser speech recognition that adds dictation to the editable prompt without sending it.

Do not refactor or change V1 `/` and `POST /api/chat`. Do not alter V2 `/v2` or `/api/v2/conversations`. Additive route and dependency registration is allowed only when required for V3.

The shared Angular shell must expose V1, V2, and V3 links and mark the active route.

## Skills
- For V3 Angular work, read and follow `.github/skills/frontend-chat-ui-v3/SKILL.md`.
- For V3 ASP.NET Core work, read and follow `.github/skills/backend-chat-api-v3/SKILL.md`.
- For SQL Server database creation, connection setup, or schema changes, read and follow `.github/skills/sql-server-database-creation/SKILL.md`.
- The isolated EF Core alternative is under `ChatBackend/V3Ef/` at `/api/v3-ef`; preserve the ADO.NET implementation under `ChatBackend/V3/` unless explicitly asked to change it.
- The EF Core API shares V3 tables and user accounts but has a separate cookie scheme; users must authenticate separately when switching between API variants.
- For changes spanning both projects, keep V3 DTOs, both API route variants, SSE event shapes, retry semantics, cache invalidation, and SQL Server behavior aligned.
- Do not alter V1 or V2 skills or agents for V3 maintenance.

## Coding Standards
- Angular: standalone components, signals, Angular control flow, Bootstrap utilities, component CSS, visible loading/error states, and focused tests.
- Keep login/register validation errors associated with their fields and accessible; never submit invalid credentials or auto-send speech transcripts.
- Keep V3 templates and component CSS separate from V2; reuse V2 component behavior only for the inherited state and actions.
- .NET: separate V3 controllers, models, store, and registration; async/await; cancellation tokens; safe SSE errors; parameterized SQL Server queries.
- Keep database files and conversation content out of source control.
- Never expose OpenAI credentials or raw provider errors.
- Preserve retry semantics: remove only the retained partial assistant reply and retry the saved incomplete user message.
- Renaming updates the title without moving the conversation by message activity.
- Sending or retrying a message updates conversation activity so active conversations sort first.

## Definition of Done
- Implementation is isolated to V3 except shared navigation or additive DI/route registration.
- V1 and V2 routes, contracts, UI, and behavior remain unchanged.
- Shared navigation switches among `/`, `/v2`, and `/v3`.
- The V3 UI uses `/api/v3-ef`; both API variants continue to share the SQL Server schema and preserve their separate cookie sessions.
- `dotnet build` passes for `ChatBackend`.
- `npm run build` and focused tests pass for `ChatUI`.
- Exercise V3 create/load/delete and stream/retry behavior, or clearly state what could not be verified.
- Update V3 skills and `docs/ROADMAP.md` if V3 architecture or supported behavior changes.

## Completion Summary
- For every bug fix, explicitly report its specific root cause and solution.
- For features, describe implementation and user-visible behavior.
- Include changed files and verification performed; state validation limitations clearly.

Use this format:
- Root cause:
- Solution:
- Changed files:
- Verification:
