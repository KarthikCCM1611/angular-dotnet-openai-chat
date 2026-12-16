# Angular .NET OpenAI Chat

A simple, full-stack chat application: Angular 21 sends a user's message and conversation history to an ASP.NET Core 10 API, which calls the OpenAI Chat Completions API and returns the assistant's reply.

The repository also includes a custom Copilot agent and frontend/backend skills to guide bug fixes and feature development.

## Features

- Chat UI with conversation history, loading indicator, friendly errors, and auto-scroll.
- ASP.NET Core `POST /api/chat` endpoint with a typed `HttpClient` service.
- Swagger UI for manually testing the API in Development.
- Daily audit log files named by IST date, with request/response, token usage, and error details.
- Custom Copilot agent and skills for maintaining the frontend and backend.

## Requirements

- .NET 10 SDK
- Node.js 20 or later and npm
- An OpenAI API key with access to the configured model

## Create an OpenAI API key

1. Sign in to the [OpenAI Platform](https://platform.openai.com/).
2. Open the API keys section and create a new secret key.
3. Copy the key when it is displayed; it may not be shown again.

### Configure the key in `appsettings.json`

For local development, open `ChatBackend/appsettings.json` and set `OpenAI:ApiKey`:

```json
{
  "OpenAI": {
    "ApiKey": "YOUR_OPENAI_API_KEY",
    "Model": "gpt-6-luna",
    "BaseUrl": "https://api.openai.com/v1/"
  }
}
```

Replace the placeholder with your key. **Never commit a real API key or push it to GitHub.** Before committing, restore the checked-in value to an empty string. If a key has been committed or otherwise exposed, revoke it and create a replacement.

The safer option is .NET user-secrets, which keeps the key outside the project files:

```powershell
cd "ChatBackend"
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_OPENAI_API_KEY"
```

Alternatively, set the environment variable `OpenAI__ApiKey`.

## Run locally

Start the backend in one terminal:

```powershell
cd "ChatBackend"
dotnet run
```

The API listens at `http://localhost:5296` with the provided Development launch profile.

Start the frontend in another terminal:

```powershell
cd "ChatUI"
npm install
npm start
```

Open [http://localhost:4200](http://localhost:4200).

## Test and API documentation

In Development, open Swagger UI at [http://localhost:5296/swagger](http://localhost:5296/swagger). Expand `POST /api/Chat`, choose **Try it out**, and submit:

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

The backend creates `ChatBackend/Logs/chat-log-yyyy-MM-dd.txt` using the current IST date, at startup and at midnight IST. Successful AI calls log the submitted prompt/history, assistant reply, token usage when provided by the API, timing, and provider request details. Failed API requests also log bounded request and response bodies with diagnostic metadata.

These logs can contain sensitive conversation content. Restrict access to them and delete them when no longer needed. The log directory is excluded from Git.

## Copilot customization

- `.github/agents/chat-app-engineer.agent.md`: custom agent for the chat application.
- `.github/skills/frontend-chat-ui/SKILL.md`: Angular UI maintenance skill.
- `.github/skills/backend-chat-api/SKILL.md`: ASP.NET Core API maintenance skill.

The custom agent follows the skills for bug fixes and features, and its completion summaries report bug root cause/solution or feature implementation and user-visible behavior.

## Roadmap

See [docs/ROADMAP.md](docs/ROADMAP.md) for the planned V1, V2, and V3 milestones.
