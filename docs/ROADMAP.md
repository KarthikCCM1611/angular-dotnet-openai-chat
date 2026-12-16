# Chat Application Roadmap

## V1 - Basic Chat
- Angular chat interface with conversation history in component state.
- ASP.NET Core controller and service calling the OpenAI Chat Completions API.
- CORS, configuration, secret setup, logging, loading, and error states.

## V2 - Streaming and Persistence
- Implemented in a separate Angular `/v2` route and `/api/v2/conversations` API; the V1 chat route, request contract, component, service, controller, and service remain unchanged.
- Stream assistant responses to the UI using server-sent events.
- Persist V2 conversations and messages in the local, Git-ignored `ChatBackend/Data/v2-conversations.json` file.
- Support creating, selecting, reloading, renaming, and deleting conversations.
- Allow the first prompt to create a conversation automatically and derive its initial title from the prompt.
- Open V2 in a blank new-chat state without automatically selecting a saved conversation.
- Cache conversation details on the client and server, keeping cached values synchronized with conversation changes.
- Write V2 generation prompts, assistant output, and provider token usage to the Git-ignored daily audit log.
- Audit every V2 API operation with its outcome and status in the Git-ignored daily audit log.
- Order conversations by recent message activity; renaming a conversation does not affect its position.
- Support retrying an incomplete response and stopping generation; partial replies are retained so users can retry.
- V2 has no authentication and is intended for trusted local development only.

## V3 - Production Hardening
- Authentication and authorization.
- Database migrations and caching.
- Rate limiting and request budgets.
- Health checks, monitoring, telemetry, and deployment configuration.
