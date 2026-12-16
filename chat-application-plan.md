# ROLE
You are a senior full-stack engineer (Angular 21 + .NET 10) working in VS Code Copilot Agent mode.
Build a simple, working Version 1 of a chat application, then create a custom agent and two skills for maintaining it.

# EXISTING PROJECTS (already created, do not recreate)
- Frontend: Angular app in the folder `ChatUI`
- Backend: ASP.NET Core Web API in the folder `ChatBackend`
First inspect both projects and detect the installed Angular and .NET versions, then follow their conventions (e.g. standalone components if the Angular version uses them, minimal hosting model in .NET).

# GOAL (VERSION 1: BASIC FLOW ONLY)
A user types a message in a chat UI, the Angular app sends it to the .NET API, the API calls the OpenAI API, and the reply is shown in the chat window. Keep it simple. Do NOT add streaming, authentication, database, caching, or rate limiting yet. Those are for later versions.

# TECH STACK
- Frontend: Angular, Bootstrap 5 (via npm), plain CSS
- Backend: ASP.NET Core Web API (C#) controller based
- LLM: OpenAI API, model name `gpt-6-luna`, API key supplied by me

# BACKEND REQUIREMENTS (ChatBackend)
- Exactly ONE controller: `ChatController` with `POST /api/chat`
  - Request: { "message": string, "history": [ { "role": "user" | "assistant", "content": string } ] }
  - Response: { "reply": string }
  - Return 400 for an empty message and 500 with a clear, safe error message if the OpenAI call fails
- Exactly ONE service: `ChatService` behind an interface `IChatService`, registered in DI
  - Calls the OpenAI Chat Completions endpoint using a typed `HttpClient` (IHttpClientFactory)
  - Sends a system prompt ("You are a helpful assistant") + history + the new message
  - Uses async/await and a CancellationToken
- Simple DTOs/models in a `Models` folder
- Configuration via an `OpenAI` section: ApiKey, Model, BaseUrl (default https://api.openai.com/v1/), bound with the options pattern
  - Model must come from config (default `gpt-6-luna`), never hardcoded in the service
  - API key must NOT be in appsettings.json or source control. Use `dotnet user-secrets` (or an environment variable) and give me the exact command to set it
- CORS policy allowing http://localhost:4200
- Swagger enabled in Development
- Basic logging with ILogger

# FRONTEND REQUIREMENTS (ChatUI)
- Install Bootstrap 5 and register its CSS in angular.json
- One `ChatService` (Angular service) that calls `POST /api/chat` using HttpClient; API base URL in the environment file
- One `chat` component with:
  - Message list: user messages right-aligned, assistant messages left-aligned (Bootstrap + small custom CSS)
  - Input box + Send button (Enter to send), disabled while waiting
  - "Typing..." / loading indicator
  - Auto-scroll to the latest message
  - Friendly error message if the API call fails
  - Conversation history kept in the component state and sent with each request
- Responsive, clean layout using Bootstrap utilities
- Wire the chat component as the default route

# WORKING METHOD
1. Briefly state the plan and the files you will create or change.
2. Implement the backend first, then the frontend.
3. Run `dotnet build` and `ng build` and fix any errors.
4. Tell me how to run both apps and where to put my API key.
5. Do not ask me questions unless truly blocked. State assumptions instead.
6. Create `docs/ROADMAP.md` listing planned versions (V1 basic chat, V2 streaming + persistence, V3 production hardening) so the project can grow cleanly.

# AFTER THE APP WORKS, CREATE COPILOT CUSTOMIZATION FILES

## 1. Skill: `.github/skills/frontend-chat-ui/SKILL.md`
- Frontmatter: `name: frontend-chat-ui` (must match the folder name) and a clear `description` saying when to use it (Angular/ChatUI bug fixes and features)
- Content: ChatUI folder structure, component and service responsibilities, how the API is called, Bootstrap/CSS conventions, how to run, build, and test
- Workflow: reproduce, locate, fix, add or update a test, run build/tests
- Checklist of common issues: CORS, API URL/environment, change detection, subscription leaks, scroll behavior, loading/error states
- A short template for summarizing a change

## 2. Skill: `.github/skills/backend-chat-api/SKILL.md`
- Frontmatter: `name: backend-chat-api` (must match the folder name) and a clear `description` saying when to use it (ChatBackend/.NET bug fixes and features)
- Content: ChatBackend structure, controller and service responsibilities, DI and options configuration, how the OpenAI call is made, how secrets are managed, how to run, build, and test
- Workflow: reproduce, locate, fix, add or update a test, run build/tests
- Checklist of common issues: invalid API key, wrong model name, CORS, timeouts, JSON mapping, empty or invalid requests, OpenAI error responses
- A short template for summarizing a change

## 3. Custom agent: `.github/agents/chat-app-engineer.agent.md`
- Frontmatter: `name`, `description`, and `tools` (codebase search, file editing, terminal, problems)
- Body: role, overall architecture (ChatUI -> ChatController -> ChatService -> OpenAI), current version scope (V1) and what is out of scope, coding standards, definition of done
- Explicitly reference both skills:
  - For anything in `ChatUI`, read and follow `.github/skills/frontend-chat-ui/SKILL.md`
  - For anything in `ChatBackend`, read and follow `.github/skills/backend-chat-api/SKILL.md`
  - For changes that touch both, follow both and keep the request/response contract in sync
- Instruct it to update the skills and docs/ROADMAP.md when the architecture changes in a new version

# FINAL OUTPUT
- Working code in ChatUI and ChatBackend
- The two skill files and the custom agent file
- A short summary: files created, how to run both apps, how to set the API key, and the next steps for V2