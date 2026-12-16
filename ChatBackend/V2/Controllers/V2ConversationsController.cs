using System.Text;
using System.Text.Json;
using ChatBackend.Logging;
using ChatBackend.V2.Models;
using ChatBackend.V2.Persistence;
using ChatBackend.V2.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatBackend.V2.Controllers;

[ApiController]
[Route("api/v2/conversations")]
public sealed class V2ConversationsController(
    V2ConversationStore conversationStore,
    V2ChatService chatService,
    IHostEnvironment environment,
    ILogger<V2ConversationsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<V2ConversationSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<V2ConversationSummary>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await conversationStore.GetAllAsync(cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<V2Conversation>(StatusCodes.Status201Created)]
    public async Task<ActionResult<V2Conversation>> Create(
        CancellationToken cancellationToken)
    {
        var conversation = await conversationStore.CreateAsync(cancellationToken);
        return CreatedAtAction(
            nameof(Get),
            new { conversationId = conversation.Id },
            conversation);
    }

    [HttpGet("{conversationId:guid}")]
    [ProducesResponseType<V2Conversation>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<V2Conversation>> Get(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var conversation = await conversationStore.GetAsync(
            conversationId,
            cancellationToken);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    [HttpPut("{conversationId:guid}")]
    [ProducesResponseType<V2ConversationSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<V2ConversationSummary>> Rename(
        Guid conversationId,
        [FromBody] V2RenameConversationRequest request,
        CancellationToken cancellationToken)
    {
        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest(new { error = "A conversation name is required." });
        }

        var conversation = await conversationStore.RenameAsync(
            conversationId,
            title,
            cancellationToken);
        return conversation is null
            ? NotFound()
            : Ok(new V2ConversationSummary(
                conversation.Id,
                conversation.Title,
                conversation.CreatedAtUtc,
                conversation.UpdatedAtUtc));
    }

    [HttpDelete("{conversationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var deleted = await conversationStore.DeleteAsync(
            conversationId,
            cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPost("{conversationId:guid}/messages/stream")]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> StreamMessage(
        Guid conversationId,
        [FromBody] V2SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { error = "Message is required." });
        }

        var conversation = await conversationStore.GetAsync(
            conversationId,
            cancellationToken);
        if (conversation is null)
        {
            return NotFound();
        }

        conversation = await conversationStore.AppendMessageAsync(
            conversationId,
            "user",
            request.Message.Trim(),
            cancellationToken);
        if (conversation is null)
        {
            return NotFound();
        }

        return await StreamResponseAsync(conversation, cancellationToken);
    }

    [HttpPost("{conversationId:guid}/messages/retry/stream")]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RetryMessage(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var existingConversation = await conversationStore.GetAsync(
            conversationId,
            cancellationToken);
        if (existingConversation is null)
        {
            return NotFound();
        }

        var conversation = await conversationStore.PrepareRetryAsync(
            conversationId,
            cancellationToken);
        if (conversation is null)
        {
            return BadRequest(new { error = "There is no incomplete message to retry." });
        }

        return await StreamResponseAsync(conversation, cancellationToken);
    }

    private async Task<IActionResult> StreamResponseAsync(
        V2Conversation conversation,
        CancellationToken cancellationToken)
    {
        var conversationId = conversation.Id;
        Response.ContentType = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";
        var reply = new StringBuilder();
        var inputPrompt = conversation.Messages
            .LastOrDefault(message => message.Role == "user")?.Content;
        var inputMessages = conversation.Messages
            .Select(message => new { message.Role, message.Content })
            .ToArray();
        V2TokenUsage? tokenUsage = null;
        var outcome = "failed";
        var assistantSaved = false;

        try
        {
            await foreach (var update in chatService.StreamReplyAsync(
                conversation.Messages,
                cancellationToken))
            {
                tokenUsage = update.Usage ?? tokenUsage;
                if (string.IsNullOrEmpty(update.Delta))
                {
                    continue;
                }

                reply.Append(update.Delta);
                await WriteEventAsync(new { delta = update.Delta }, cancellationToken);
            }

            if (reply.Length == 0)
            {
                throw new InvalidOperationException(
                    "The OpenAI API returned no assistant reply.");
            }

            var savedConversation = await conversationStore.AppendMessageAsync(
                conversationId,
                "assistant",
                reply.ToString(),
                cancellationToken);
            if (savedConversation is null)
            {
                throw new InvalidOperationException(
                    "The conversation was removed before the response could be saved.");
            }
            assistantSaved = true;
            outcome = "completed";
            await WriteEventAsync(new { done = true }, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            outcome = assistantSaved ? "completed" : "cancelled";
            if (reply.Length > 0 && !assistantSaved)
            {
                await conversationStore.AppendMessageAsync(
                    conversationId,
                    "assistant",
                    reply.ToString(),
                    CancellationToken.None,
                    isPartial: true);
            }
            return new EmptyResult();
        }
        catch (Exception exception)
        {
            outcome = assistantSaved ? "completed" : "failed";
            logger.LogError(
                exception,
                "V2 chat stream failed for conversation {ConversationId}.",
                conversationId);
            if (reply.Length > 0 && !assistantSaved)
            {
                await conversationStore.AppendMessageAsync(
                    conversationId,
                    "assistant",
                    reply.ToString(),
                    CancellationToken.None,
                    isPartial: true);
            }
            await WriteEventAsync(
                new { error = "Unable to complete the assistant response. Please try again." },
                CancellationToken.None);
        }

        finally
        {
            await ChatAuditLog.WriteAsync(
                environment.ContentRootPath,
                new
                {
                    TimestampUtc = DateTimeOffset.UtcNow,
                    Outcome = $"assistant-response-{outcome}",
                    RequestId = HttpContext.TraceIdentifier,
                    ConversationId = conversationId,
                    InputPrompt = inputPrompt,
                    InputMessages = inputMessages,
                    OutputPrompt = reply.ToString(),
                    InputTokens = tokenUsage?.InputTokens,
                    OutputTokens = tokenUsage?.OutputTokens,
                    TokenUsageAvailable = tokenUsage?.InputTokens is not null
                        && tokenUsage.OutputTokens is not null
                },
                logger);
        }

        return new EmptyResult();
    }

    private async Task WriteEventAsync(object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload);
        await Response.WriteAsync($"data: {json}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
