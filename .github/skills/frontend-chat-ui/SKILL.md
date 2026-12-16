---
name: frontend-chat-ui
description: Use for Angular ChatUI features and bug fixes, including the chat component, HttpClient service, routing, Bootstrap styling, and environments.
---

# Frontend Chat UI

## Structure
- `ChatUI/src/app/chat/chat.ts`: chat state and interactions.
- `ChatUI/src/app/chat/chat.html`: message list, loading, error, and input UI.
- `ChatUI/src/app/chat/chat.css`: chat-specific responsive styles.
- `ChatUI/src/app/chat/chat.service.ts`: HTTP contract with the backend.
- `ChatUI/src/environments/environment*.ts`: API base URL.
- `ChatUI/src/app/app.routes.ts`: V1 default route (`/`) and V2 route (`/v2`).
- `ChatUI/src/app/app.ts`, `app.html`, and `app.css`: shared shell and navigation between versions.
- `ChatUI/src/app/app.spec.ts`: app shell and route navigation tests.

## Responsibilities
- Keep one `ChatService` for `/api/chat`.
- Keep conversation history in component state and send it with every new request.
- Use standalone components and Angular control-flow syntax.
- Use Bootstrap utilities and classes plus small component CSS.
- Show a loading state and friendly error state; disable send while waiting.
- Scroll after messages and loading indicators change.
- Keep the composer visible in long chats by scrolling the message pane, not the page.
- Keep shared version navigation in the app shell: V1 links to `/`, V2 links to `/v2`, and the active route is indicated. Do not duplicate version navigation inside chat components.
- Preserve the V1 default route and V1 chat contract when updating shared navigation.

## Run, Build, and Test
```powershell
cd "e:\My projects\ChatApplication\ChatUI"
npm start
npm run build
npm test
```

## Workflow
1. Reproduce the issue and inspect browser/network output.
2. Locate the owning component, template, service, route, or environment.
3. Make the smallest fix that preserves the request/response contract.
4. Add or update a focused Angular test.
5. Run `npm run build` and `npm test`.

## Checklist
- CORS origin and backend URL.
- API URL in the environment file.
- Change detection after asynchronous responses.
- Unsubscribe or complete one-shot HTTP subscriptions.
- Auto-scroll to the latest message.
- Loading and error states remain consistent.
- Send button and Enter key do not duplicate submissions.
- User messages align right and assistant messages align left.
- Verify the shared navigation appears on both routes and switches correctly between V1 (`/`) and V2 (`/v2`).

## Change Summary Template
- Area:
- Changed:
- Verified:
