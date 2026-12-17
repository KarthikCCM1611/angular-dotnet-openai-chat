using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ChatBackend.V2.Models;
using ChatBackend.V2.Services;
using ChatBackend.V3.Models;
using ChatBackend.V3Ef.Filters;
using ChatBackend.V3Ef.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatBackend.V3Ef.Controllers;

[ApiController]
[Route("api/v3-ef/conversations")]
[Authorize(AuthenticationSchemes = V3EfAuthenticationDefaults.Scheme)]
[ServiceFilter(typeof(V3EfAntiforgeryFilter))]
public sealed class V3EfConversationsController(
    V3EfConversationStore conversationStore,
    V2ChatService chatService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<V3ConversationSummary>>> GetAll(
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        return userId is null
            ? Unauthorized()
            : Ok(await conversationStore.GetAllAsync(userId, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<V3Conversation>> Create(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Unauthorized();
        }

        var conversation = await conversationStore.CreateAsync(userId, cancellationToken);
        return CreatedAtAction(nameof(Get), new { conversationId = conversation.Id }, conversation);
    }

    [HttpGet("{conversationId:guid}")]
    public async Task<ActionResult<V3Conversation>> Get(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Unauthorized();
        }

        var conversation = await conversationStore.GetAsync(userId, conversationId, cancellationToken);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    [HttpPut("{conversationId:guid}")]
    public async Task<ActionResult<V3ConversationSummary>> Rename(
        Guid conversationId,
        [FromBody] V3RenameConversationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Unauthorized();
        }

        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest(new { error = "A conversation name is required." });
        }

        var conversation = await conversationStore.RenameAsync(
            userId,
            conversationId,
            title,
            cancellationToken);
        return conversation is null
            ? NotFound()
            : Ok(new V3ConversationSummary(
                conversation.Id,
                conversation.Title,
                conversation.CreatedAtUtc,
                conversation.UpdatedAtUtc));
    }

    [HttpDelete("{conversationId:guid}")]
    public async Task<IActionResult> Delete(Guid conversationId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Unauthorized();
        }

        return await conversationStore.DeleteAsync(userId, conversationId, cancellationToken)
            ? NoContent()
            : NotFound();
    }

    [HttpPost("{conversationId:guid}/messages/stream")]
    [Produces("text/event-stream")]
    public async Task<IActionResult> StreamMessage(
        Guid conversationId,
        [FromBody] V3SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Unauthorized();
        }

        var message = request.Message.Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            return BadRequest(new { error = "A message is required." });
        }

        var existing = await conversationStore.GetAsync(userId, conversationId, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var conversation = await conversationStore.AppendMessageAsync(
            userId,
            conversationId,
            "user",
            message,
            false,
            cancellationToken);
        return conversation is null
            ? NotFound()
            : await StreamResponseAsync(userId, conversation, cancellationToken);
    }

    [HttpPost("{conversationId:guid}/messages/retry/stream")]
    [Produces("text/event-stream")]
    public async Task<IActionResult> RetryMessage(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return Unauthorized();
        }

        var existing = await conversationStore.GetAsync(userId, conversationId, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var conversation = await conversationStore.PrepareRetryAsync(
            userId,
            conversationId,
            cancellationToken);
        if (conversation is null)
        {
            return BadRequest(new { error = "There is no incomplete message to retry." });
        }

        return await StreamResponseAsync(userId, conversation, cancellationToken);
    }

    private async Task<IActionResult> StreamResponseAsync(
        string userId,
        V3Conversation conversation,
        CancellationToken cancellationToken)
    {
        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";
        await conversationStore.AppendMessageAsync(
            userId,
            conversation.Id,
            "assistant",
            "",
            true,
            cancellationToken);

        var input = conversation.Messages
            .Select(message => new V2ConversationMessage(
                message.Role,
                message.Content,
                message.CreatedAtUtc)
            {
                IsPartial = message.IsPartial
            })
            .ToList();
        var output = new StringBuilder();
        try
        {
            await foreach (var update in chatService.StreamReplyAsync(input, cancellationToken))
            {
                if (!string.IsNullOrEmpty(update.Delta))
                {
                    output.Append(update.Delta);
                    await WriteEventAsync(new { delta = update.Delta }, cancellationToken);
                }
            }

            await conversationStore.UpdateAssistantAsync(
                userId,
                conversation.Id,
                output.ToString(),
                false,
                cancellationToken);
            await WriteEventAsync(new { done = true }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            await conversationStore.UpdateAssistantAsync(
                userId,
                conversation.Id,
                output.ToString(),
                true,
                CancellationToken.None);
            await WriteEventAsync(new { done = true }, CancellationToken.None);
        }
        catch
        {
            await conversationStore.UpdateAssistantAsync(
                userId,
                conversation.Id,
                output.ToString(),
                true,
                CancellationToken.None);
            await WriteEventAsync(
                new { error = "The assistant response could not be completed." },
                CancellationToken.None);
        }

        return new EmptyResult();
    }

    private async Task WriteEventAsync(object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload);
        await Response.WriteAsync($"data: {json}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
