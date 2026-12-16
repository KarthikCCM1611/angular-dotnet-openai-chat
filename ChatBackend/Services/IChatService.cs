using ChatBackend.Models;

namespace ChatBackend.Services;

public interface IChatService
{
    Task<string> GetReplyAsync(
        string message,
        IReadOnlyList<ChatMessage> history,
        CancellationToken cancellationToken);
}
