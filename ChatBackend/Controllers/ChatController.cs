using ChatBackend.Models;
using ChatBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ChatController(
    IChatService chatService,
    ILogger<ChatController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ChatResponse>> Post(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { error = "Message is required." });
        }

        try
        {
            var reply = await chatService.GetReplyAsync(
                request.Message,
                request.History ?? [],
                cancellationToken);

            return Ok(new ChatResponse(reply));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "OpenAI chat request failed.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { error = "Unable to get a response from the assistant. Please try again." });
        }
    }
}
