# Chat Application Roadmap

## V1 - Basic Chat
- Angular chat interface with conversation history in component state.
- ASP.NET Core controller and service calling the OpenAI Chat Completions API.
- CORS, configuration, secret setup, logging, loading, and error states.

## V2 - Streaming and Persistence
- Stream assistant responses to the UI.
- Persist conversations and messages.
- Add conversation selection and reload.
- Add reconnection and retry handling.

## V3 - Production Hardening
- Authentication and authorization.
- Database migrations and caching.
- Rate limiting and request budgets.
- Health checks, monitoring, telemetry, and deployment configuration.
