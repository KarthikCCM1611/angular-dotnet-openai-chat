---
name: frontend-chat-ui-v3
description: Use for V3 Angular chat features and fixes, including authenticated SQL Server-backed conversations, V3 routing, streaming, retry, voice input, and field validation.
---

# V3 Frontend Chat UI

## Structure
- `ChatUI/src/app/v3-chat/v3-chat.ts`: V3 route component.
- `ChatUI/src/app/v3-chat/v3-chat.html`: V3-specific conversation and chat template.
- `ChatUI/src/app/v3-chat/v3-chat.css`: V3-specific responsive layout styling.
- `ChatUI/src/app/v3-chat/v3-chat.service.ts`: V3 API base URL and inherited V2 conversation/SSE behavior.
- `ChatUI/src/app/v3-chat/v3-auth.service.ts`: V3 cookie-session, current-user, and antiforgery client.
- `ChatUI/src/app/v3-chat/v3-auth.guard.ts`: protects `/v3` and redirects signed-out users to `/login`.
- `ChatUI/src/app/v3-chat/v3-auth-page.*`: V3 account creation and sign-in UI.
- `ChatUI/src/app/v3-chat/v3-auth-page.spec.ts`: focused login/register validation tests.
- `ChatUI/src/app/v2-chat/v2-chat.ts`: shared V2-equivalent UI state, actions, and caching used by V3.
- `ChatUI/src/app/app.routes.ts`: registers V3 at `/v3`; the empty path remains V1.
- `ChatUI/src/app/app.html`: shared V1/V2/V3 navigation.
- `ChatUI/src/environments/environment*.ts`: shared backend base URL.

## Responsibilities
- Keep V3 UI state and API client separate from V1.
- Reuse the V2 UI behavior only through additive V3 composition; do not modify V1 or V2 request contracts.
- The current V3 client uses `/api/v3-ef/conversations` and `/api/v3-ef/auth`; the ADO.NET alternatives are `/api/v3/conversations` and `/api/v3/auth`.
- Keep both API variants compatible with the same V3 DTOs and shared SQL Server data. They use distinct cookie schemes, so a session from one API is not a session for the other.
- Require a valid server session to enter `/v3`; use `/login` and `/register` for V3 accounts.
- Show field-level validation labels and invalid styling for required/invalid email, password length, and password confirmation. Keep server authentication failures visible in the page-level alert.
- Send session cookies and antiforgery headers with all V3 API mutations; never store credentials or session tokens in browser storage.
- On sign-out, clear V3 conversation caches before navigating away.
- Consume `data:` JSON SSE events containing `delta`, `done`, or `error` with `fetch` and a `ReadableStream`.
- Pass `AbortSignal` when streaming and reload persisted partial output after stop.
- Handle HTTP failures, stream failures, premature stream closure, and reload failures visibly.
- Start V3 in a blank new-chat state.
- Cache loaded conversation details so revisiting a conversation avoids another GET.
- Invalidate or synchronize caches after create, stream, retry, rename, and delete mutations.
- Sending the first prompt creates a conversation and supplies its initial title.
- Support browser speech recognition in the V3 composer, append interim/final transcripts to the editable draft, and never auto-send recognized speech.
- Show microphone permission/recognition errors and a clear unsupported-browser state; stop recognition when the component is destroyed. Browser speech services may process captured audio.
- Move message-active conversations to the top; renaming must preserve list position.
- Keep the composer visible and constrain scrolling to conversation/message panes.
- Preserve explicit delete confirmation and accessible controls.

## Run, Build, and Test
```powershell
cd "e:\My projects\ChatApplication\ChatUI"
npm start
npm run build
npm test
```

Open `http://localhost:4200/v3`; signed-out users are redirected to `/login` and can create an account at `/register`. Use the shared navbar to switch among V1, V2, and V3.

## Workflow
1. Reproduce the issue at `/v3` and inspect browser/network output.
2. Locate the owning V3 wrapper, service, shared component, or route.
3. Keep V3 client behavior and DTO usage aligned with the active `/api/v3-ef` API and the parallel `/api/v3` API.
4. Add or update focused V3 tests.
5. Run `npm run build` and `npm test`.

## Checklist
- Preserve V1 `/` and V2 `/v2` behavior and routes.
- Verify unauthenticated V3 navigation redirects to login and authenticated navigation returns to the requested V3 route.
- Verify login, registration, logout, session-cookie requests, and antiforgery headers.
- Verify field errors display inline with invalid borders on both login and registration, and invalid forms never call the API.
- Verify confirmation-password mismatch is associated with its field and clears when corrected.
- Verify the V3 conversation list contains only the authenticated user's history.
- Confirm V3 create/list/select/rename/delete/reload behavior.
- Confirm the blank new-chat state remains active while saved conversations load.
- Confirm the first prompt creates and sends to a V3 conversation.
- Confirm revisiting a loaded conversation avoids a detail request and mutations do not leave stale cache state.
- Confirm SSE `delta`, `done`, and `error` events and premature stream closure.
- Confirm retry targets the incomplete user message without duplicating it.
- Confirm stop aborts the request and reloads partial output.
- Confirm network/API failures remain visible and loading controls reset.
- Confirm voice input is editable, is not auto-submitted, and unsupported or denied microphone access has a visible explanation.
- Do not log or expose conversation contents or credentials.

## Change Summary Template
- Area:
- Changed:
- Verified:
