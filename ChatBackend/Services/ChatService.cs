using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChatBackend.Logging;
using ChatBackend.Models;
using Microsoft.Extensions.Options;

namespace ChatBackend.Services;

public sealed class ChatService(
    HttpClient httpClient,
    IOptions<OpenAIOptions> options,
    IHostEnvironment environment,
    ILogger<ChatService> logger) : IChatService
{
    private readonly OpenAIOptions _options = options.Value;

    public async Task<string> GetReplyAsync(
        string message,
        IReadOnlyList<ChatMessage> history,
        CancellationToken cancellationToken)
    {
        var messages = new List<OpenAIMessage>
        {
            new("system", "You are a helpful assistant")
        };

        messages.AddRange(history
            .Where(item =>
                (item.Role == "user" || item.Role == "assistant")
                && !string.IsNullOrWhiteSpace(item.Content))
            .Select(item => new OpenAIMessage(item.Role, item.Content)));
        messages.Add(new OpenAIMessage("user", message));

        var requestPayload = new OpenAIChatRequest(_options.Model, messages);
        var requestId = Guid.NewGuid().ToString("N");
        var startedAt = Stopwatch.GetTimestamp();
        int? statusCode = null;
        string? providerRequestId = null;
        string? providerResponseBody = null;

        try
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                throw new InvalidOperationException("The OpenAI API key is not configured.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            request.Content = JsonContent.Create(requestPayload);

            logger.LogInformation(
                "Sending chat request {RequestId} to OpenAI using model {Model}.",
                requestId,
                _options.Model);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            statusCode = (int)response.StatusCode;
            providerRequestId = response.Headers.TryGetValues("x-request-id", out var requestIds)
                ? requestIds.FirstOrDefault()
                : null;
            providerResponseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"The OpenAI API returned HTTP {statusCode}.",
                    null,
                    response.StatusCode);
            }

            var payload = JsonSerializer.Deserialize<OpenAIChatResponse>(providerResponseBody);
            var choice = payload?.Choices?.FirstOrDefault();
            var reply = choice?.Message?.Content;
            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new InvalidOperationException("The OpenAI API returned no assistant reply.");
            }

            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            await ChatAuditLog.WriteAsync(
                environment.ContentRootPath,
                new
                {
                    TimestampUtc = DateTimeOffset.UtcNow,
                    RequestId = requestId,
                    Outcome = "success",
                    Model = payload?.Model ?? _options.Model,
                    Input = requestPayload,
                    Output = reply.Trim(),
                    choice.FinishReason,
                    Usage = payload.Usage,
                    ProviderResponseId = payload.Id,
                    HttpStatusCode = statusCode,
                    ProviderRequestId = providerRequestId,
                    ElapsedMilliseconds = elapsedMilliseconds
                },
                logger);

            return reply.Trim();
        }
        catch (Exception exception)
        {
            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            logger.LogError(
                exception,
                "Chat request {RequestId} failed for model {Model}.",
                requestId,
                _options.Model);

            await ChatAuditLog.WriteAsync(
                environment.ContentRootPath,
                new
                {
                    TimestampUtc = DateTimeOffset.UtcNow,
                    RequestId = requestId,
                    Outcome = "error",
                    Model = _options.Model,
                    Input = requestPayload,
                    HttpStatusCode = statusCode,
                    ProviderRequestId = providerRequestId,
                    ProviderResponseBody = providerResponseBody,
                    ElapsedMilliseconds = elapsedMilliseconds,
                    ErrorType = exception.GetType().FullName,
                    Error = exception.ToString()
                },
                logger);

            throw;
        }
    }

    private sealed record OpenAIChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<OpenAIMessage> Messages);

    private sealed record OpenAIMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed class OpenAIChatResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; init; }

        [JsonPropertyName("model")]
        public string? Model { get; init; }

        [JsonPropertyName("choices")]
        public List<OpenAIChoice>? Choices { get; init; }

        [JsonPropertyName("usage")]
        public OpenAIUsage? Usage { get; init; }
    }

    private sealed class OpenAIChoice
    {
        [JsonPropertyName("message")]
        public OpenAIResponseMessage? Message { get; init; }

        [JsonPropertyName("finish_reason")]
        public string? FinishReason { get; init; }
    }

    private sealed class OpenAIResponseMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; init; }
    }

    private sealed class OpenAIUsage
    {
        [JsonPropertyName("prompt_tokens")]
        public int? PromptTokens { get; init; }

        [JsonPropertyName("completion_tokens")]
        public int? CompletionTokens { get; init; }

        [JsonPropertyName("total_tokens")]
        public int? TotalTokens { get; init; }
    }
}
