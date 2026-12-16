---
name: frontend-chat-ui-v2
description: Use for V2 Angular chat features and fixes, including streaming, saved conversations, V2 routing, and the V2 API client.
---

# V2 Frontend Chat UI

## Structure
- `ChatUI/src/app/v2-chat/v2-chat.ts`: V2 component state, conversation selection, stream, retry, and stop actions.
- `ChatUI/src/app/v2-chat/v2-chat.html`: V2 conversation list, message display, loading, error, and composer UI.
- `ChatUI/src/app/v2-chat/v2-chat.css`: V2-specific responsive styling.
- `ChatUI/src/app/v2-chat/v2-chat.service.ts`: V2 conversation HTTP calls and server-sent event stream reader.
- `ChatUI/src/app/v2-chat/v2-chat.spec.ts`: focused V2 component tests.
- `ChatUI/src/app/app.ts`, `app.html`, and `app.css`: shared application shell and version navigation.
- `ChatUI/src/app/app.spec.ts`: shell and V1/V2 navigation link tests.
- `ChatUI/src/app/app.routes.ts`: registers V2 at `/v2`; the empty path remains the V1 chat.
- `ChatUI/src/environments/environment*.ts`: shared backend base URL.

## Responsibilities
- Keep V2 UI, state, and client separate from V1's `Chat` component and `ChatService`.
- Use `/api/v2/conversations`; do not change the V1 `/api/chat` request/response contract.
- Consume the V2 server-sent event stream (`data:` JSON events containing `delta`, `done`, or `error`) with `fetch` and a `ReadableStream`.
- Pass an `AbortSignal` when streaming. A stopped stream may have a persisted partial assistant reply; reload persisted state and allow retry.
- Handle HTTP errors, stream errors, incomplete streams, and conversation reload failures visibly.
- Keep conversation list, selected conversation, messages, draft, loading, and retry state in the V2 component.
- Cache loaded conversation details in the client so revisiting a conversation avoids another GET; refresh or invalidate cached details after message changes, rename, and delete.
- Keep the composer available when no conversation is selected; sending the first prompt creates a conversation and uses that prompt to generate its initial title.
- Start the V2 route in a blank new-chat state; do not automatically select a saved conversation.
- Order the conversation list by recent activity: sending a prompt moves that conversation to the top, while renaming preserves its current position.
- Use standalone Angular components, signals, Angular control-flow syntax, Bootstrap utilities, and small component CSS.
- Maintain responsive layout, accessible labels, and auto-scroll behavior.
- Keep the composer visible within the viewport; constrain scrolling to the conversation and message panes rather than the whole page.
- Keep the shared shell navigation available on both versions: V1 links to `/` and V2 links to `/v2`; show the active route and preserve direct URL navigation.
- Make navigation changes in the shared app shell rather than duplicating version links inside V1/V2 chat components.
- Do not add authentication, persistence, or streaming to V1.

## Run, Build, and Test
```powershell
cd "e:\My projects\ChatApplication\ChatUI"
npm start
npm run build
npm test
```

Open `http://localhost:4200/` for V1 or `http://localhost:4200/v2` for V2. Use the shared navbar to switch between them; the default route remains V1.

## Workflow
1. Reproduce the issue at `/v2` and inspect browser/network output.
2. Locate the owning V2 component, template, service, or route.
3. Keep the V2 client in sync with `/api/v2/conversations` DTOs and SSE event shapes.
4. Add or update a focused V2 test.
5. Run `npm run build` and `npm test`.

## Checklist
- Preserve the existing empty-path V1 route and V1 files.
- Verify the shared navigation is visible on both routes, V1 points to `/`, V2 points to `/v2`, and the active route is indicated.
- Confirm conversation create/list/select/rename/delete and reload behavior.
- Confirm switching back to a loaded conversation avoids another detail API request and mutations do not leave stale cached details.
- Confirm sending a prompt with no selected conversation creates one and starts the reply stream.
- Confirm loading saved conversations leaves the blank new-chat state active.
- Confirm deleting a conversation requires an explicit confirmation.
- Confirm message activity moves a conversation to the top and renaming does not change its position.
- Confirm the composer is visible without page-level scrolling on desktop and mobile layouts.
- Confirm `delta`, `done`, and `error` SSE events are handled; detect premature stream closure.
- Confirm retry targets the last incomplete user message without duplicating it.
- Confirm stop aborts the request and reloads any persisted partial reply.
- Confirm network/API failures are visible and do not leave controls stuck in loading state.
- Do not log or expose conversation contents or credentials.

## Change Summary Template
- Area:
- Changed:
- Verified:
