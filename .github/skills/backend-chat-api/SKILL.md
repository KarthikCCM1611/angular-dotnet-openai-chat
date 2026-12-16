---
name: backend-chat-api
description: Use for ChatBackend and .NET bug fixes or features involving ChatController, ChatService, OpenAI, options, DI, CORS, and API configuration.
---

# Backend Chat API

## Structure
- `ChatBackend/Controllers/ChatController.cs`: HTTP validation and safe responses.
- `ChatBackend/Services/IChatService.cs` and `ChatService.cs`: OpenAI integration.
- `ChatBackend/Models/`: request, response, history, and options types.
- `ChatBackend/Program.cs`: DI, HTTP client, CORS, controllers, OpenAPI, and Development-only Swagger UI.

## Responsibilities
- Keep exactly one chat controller and one chat service implementation behind `IChatService`.
- Send a system prompt, conversation history, and the new message to Chat Completions.
- Read API key, model, and base URL from the bound `OpenAI` options section (`OpenAI:ApiKey`, `OpenAI:Model`, and `OpenAI:BaseUrl`).
- Use async/await and forward cancellation tokens.
- The `OpenAI:ApiKey` setting is declared in `appsettings.json`; keep its checked-in value empty. For local setup, prefer user secrets or environment variables. If putting a key in a local appsettings file, do not commit that value.
- Daily audit files are named `ChatBackend/Logs/chat-log-yyyy-MM-dd.txt` using the IST date. The backend creates today's file at startup and a hosted service creates a new file at midnight IST. Each AI call appends the sent prompt/history, assistant output, token usage when returned by the API, timing, provider request/status details, and exception details on failures. Logs are excluded from source control.
- Failed `POST /api/chat` requests also log the HTTP status, trace ID, origin, user-agent, request body, and error response body, including malformed JSON rejected before the controller. Request and response bodies are each capped at 64 KB and marked if truncated.
- Chat transcripts and provider errors can contain sensitive data. Restrict access to the log and remove it when no longer needed. Never log API keys or authorization headers.

## Run, Build, and Test
```powershell
cd "e:\My projects\ChatApplication\ChatBackend"
dotnet run
dotnet build
```

In Development, open Swagger UI at `http://localhost:5296/swagger` to inspect and call `POST /api/Chat`. The UI uses the built-in OpenAPI document at `http://localhost:5296/openapi/v1.json`.

Configure the key as `OpenAI:ApiKey`. For example, using user secrets:
```powershell
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_OPENAI_API_KEY"
```

To try the chat endpoint in Swagger UI:
1. Expand `POST /api/Chat`.
2. Select **Try it out**.
3. Use a request body such as:
   ```json
   {
     "message": "Hello",
     "history": []
   }
   ```
4. Select **Execute**. A configured OpenAI API key is required for a successful assistant response.

## Workflow
1. Reproduce the request or service failure.
2. Locate it in the controller, service, options, or HTTP configuration.
3. Fix the root issue without changing the V1 contract unexpectedly.
4. Add or update a focused test when the project has test infrastructure.
5. Run `dotnet build`, verify `/swagger` and `/openapi/v1.json` in Development, and exercise `ChatBackend.http` or Swagger's **Try it out**.

## Checklist
- Invalid or missing API key.
- Configured model name and base URL.
- CORS origin `http://localhost:4200`.
- HttpClient timeout and cancellation.
- JSON property mapping.
- Empty or malformed chat requests.
- OpenAI HTTP and response errors.
- Swagger UI is available only in Development and points to the built-in OpenAPI document.
- Never include API keys or authorization headers in logs.
- Daily local audit logs contain user-provided input, model output, and provider error details; protect and clean them up appropriately.
- Failed frontend calls capture request/response bodies only up to the configured size limit.

## Change Summary Template
- Area:
- Changed:
- Verified:
