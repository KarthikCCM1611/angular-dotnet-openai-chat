using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChatBackend.Models;
using ChatBackend.V2.Models;
using Microsoft.Extensions.Options;

namespace ChatBackend.V2.Services;

public sealed record V2ChatStreamUpdate(string? Delta, V2TokenUsage? Usage);

public sealed record V2TokenUsage(int? InputTokens, int? OutputTokens);

public sealed class V2ChatService(
    HttpClient httpClient,
    IOptions<OpenAIOptions> options)
{
    private readonly OpenAIOptions _options = options.Value;

    public async IAsyncEnumerable<V2ChatStreamUpdate> StreamReplyAsync(
        IReadOnlyList<V2ConversationMessage> history,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("The OpenAI API key is not configured.");
        }

        var messages = new List<OpenAIMessage>
        {
            new("system", "You are a helpful assistant")
        };
        messages.AddRange(history.Select(message =>
            new OpenAIMessage(message.Role, message.Content)));

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = JsonContent.Create(
            new OpenAIChatRequest(
                _options.Model,
                messages,
                true,
                new OpenAIStreamOptions(true)));

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"The OpenAI API returned HTTP {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }

            var data = line["data:".Length..].Trim();
            if (data == "[DONE]")
            {
                yield break;
            }

            using var payload = JsonDocument.Parse(data);
            var usage = ReadUsage(payload.RootElement);
            string? text = null;
            if (payload.RootElement.TryGetProperty("choices", out var choices)
                && choices.GetArrayLength() > 0
                && choices[0].TryGetProperty("delta", out var delta)
                && delta.TryGetProperty("content", out var content)
                && content.ValueKind == JsonValueKind.String)
            {
                text = content.GetString();
                if (!string.IsNullOrEmpty(text))
                {
                    yield return new V2ChatStreamUpdate(text, usage);
                    continue;
                }
            }

            if (usage is not null)
            {
                yield return new V2ChatStreamUpdate(null, usage);
            }
        }
    }

    private static V2TokenUsage? ReadUsage(JsonElement payload)
    {
        if (!payload.TryGetProperty("usage", out var usage)
            || usage.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new V2TokenUsage(
            ReadTokenCount(usage, "prompt_tokens"),
            ReadTokenCount(usage, "completion_tokens"));
    }

    private static int? ReadTokenCount(JsonElement usage, string name)
    {
        return usage.TryGetProperty(name, out var tokenCount)
            && tokenCount.ValueKind == JsonValueKind.Number
            && tokenCount.TryGetInt32(out var value)
                ? value
                : null;
    }

    private sealed record OpenAIChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<OpenAIMessage> Messages,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("stream_options")] OpenAIStreamOptions StreamOptions);

    private sealed record OpenAIStreamOptions(
        [property: JsonPropertyName("include_usage")] bool IncludeUsage);

    private sealed record OpenAIMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);
}
