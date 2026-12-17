# ChatUI

Angular 21 frontend for the V1, V2, and V3 chat experiences.

## Run locally

From this directory:

```powershell
npm install
npm start
```

Open `http://localhost:4200` for V1, `/v2` for V2, or `/v3` for V3. V3 requires an account; its `/login` and `/register` pages validate fields inline. The V3 page is protected by a server-session guard.

The V3 client currently uses the EF Core API at `/api/v3-ef`, configured through `src/environments/environment.ts`. It shares SQL Server accounts and conversation data with the ADO.NET `/api/v3` API, but the APIs issue separate sign-in cookies.

V3 supports speech-to-text in browsers that implement the Web Speech API. Dictation is added to the editable prompt and is not sent automatically. Microphone permission and browser speech-service availability are required.

## Build and test

```powershell
npm run build
npm test
```

V3 implementation guidance is in `.github/skills/frontend-chat-ui-v3/SKILL.md`.
