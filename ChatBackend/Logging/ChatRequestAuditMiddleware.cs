using System.Diagnostics;
using System.Text;

namespace ChatBackend.Logging;

public sealed class ChatRequestAuditMiddleware(
    RequestDelegate next,
    IHostEnvironment environment,
    ILogger<ChatRequestAuditMiddleware> logger)
{
    private const int MaxCapturedBodyBytes = 64 * 1024;

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsV2ConversationsApiRequest(context.Request.Path))
        {
            var stopwatch = Stopwatch.StartNew();
            var failed = false;
            try
            {
                await next(context);
            }
            catch
            {
                failed = true;
                throw;
            }
            finally
            {
                stopwatch.Stop();
                var conversationId = TryGetV2ConversationId(
                    context.Request.Path,
                    out var parsedConversationId)
                    ? parsedConversationId
                    : (Guid?)null;
                await ChatAuditLog.WriteAsync(
                    environment.ContentRootPath,
                    new
                    {
                        TimestampUtc = DateTimeOffset.UtcNow,
                        Outcome = !failed
                            && context.Response.StatusCode < StatusCodes.Status400BadRequest
                                ? "api-request-succeeded"
                                : "api-request-failed",
                        Operation = $"{context.Request.Method} {context.Request.Path.Value}",
                        RequestId = context.TraceIdentifier,
                        Method = context.Request.Method,
                        Path = context.Request.Path.Value,
                        ConversationId = conversationId,
                        HttpStatusCode = context.Response.StatusCode,
                        DurationMilliseconds = stopwatch.ElapsedMilliseconds
                    },
                    logger);
            }
            return;
        }

        if (!HttpMethods.IsPost(context.Request.Method)
            || !string.Equals(
                context.Request.Path.Value,
                "/api/chat",
                StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var (requestBody, requestTruncated) =
            await ReadRequestBodyAsync(context.Request, context.RequestAborted);

        var originalResponseBody = context.Response.Body;
        await using var capturedResponseBody = new BoundedCaptureStream(
            originalResponseBody,
            MaxCapturedBodyBytes);
        context.Response.Body = capturedResponseBody;

        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = originalResponseBody;

            if (context.Response.StatusCode >= StatusCodes.Status400BadRequest)
            {
                var responseBody = Encoding.UTF8.GetString(capturedResponseBody.CapturedBytes);
                await ChatAuditLog.WriteAsync(
                    environment.ContentRootPath,
                    new
                    {
                        TimestampUtc = DateTimeOffset.UtcNow,
                        Outcome = "http-error",
                        RequestId = context.TraceIdentifier,
                        Method = context.Request.Method,
                        Path = context.Request.Path.Value,
                        HttpStatusCode = context.Response.StatusCode,
                        ContentType = context.Request.ContentType,
                        Origin = context.Request.Headers["Origin"].ToString(),
                        UserAgent = context.Request.Headers["User-Agent"].ToString(),
                        RequestBody = requestBody,
                        RequestBodyTruncated = requestTruncated,
                        ResponseBody = responseBody,
                        ResponseBodyTruncated = capturedResponseBody.IsTruncated
                    },
                    logger);
            }
        }
    }

    private static bool IsV2ConversationsApiRequest(PathString requestPath)
    {
        const string apiPrefix = "/api/v2/conversations";
        var path = requestPath.Value;
        return string.Equals(path, apiPrefix, StringComparison.OrdinalIgnoreCase)
            || path?.StartsWith($"{apiPrefix}/", StringComparison.OrdinalIgnoreCase) == true;
    }

    private static bool TryGetV2ConversationId(
        PathString requestPath,
        out Guid conversationId)
    {
        var segments = requestPath.Value?.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries);
        if (segments is { Length: >= 4 }
            && string.Equals(segments[0], "api", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[1], "v2", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[2], "conversations", StringComparison.OrdinalIgnoreCase)
            && Guid.TryParse(segments[3], out conversationId))
        {
            return true;
        }

        conversationId = Guid.Empty;
        return false;
    }

    private static async Task<(string Body, bool Truncated)> ReadRequestBodyAsync(
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        request.EnableBuffering();
        await using var capturedBody = new MemoryStream();
        var buffer = new byte[8192];
        var truncated = false;

        while (capturedBody.Length < MaxCapturedBodyBytes)
        {
            var bytesToRead = (int)Math.Min(
                buffer.Length,
                MaxCapturedBodyBytes - capturedBody.Length);
            var bytesRead = await request.Body.ReadAsync(
                buffer.AsMemory(0, bytesToRead),
                cancellationToken);

            if (bytesRead == 0)
            {
                break;
            }

            await capturedBody.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        if (capturedBody.Length == MaxCapturedBodyBytes)
        {
            var extraByte = new byte[1];
            truncated = await request.Body.ReadAsync(extraByte, cancellationToken) > 0;
        }

        request.Body.Position = 0;
        return (Encoding.UTF8.GetString(capturedBody.ToArray()), truncated);
    }

    private sealed class BoundedCaptureStream(Stream innerStream, int maxCaptureBytes) : Stream
    {
        private readonly MemoryStream _captured = new();

        public byte[] CapturedBytes => _captured.ToArray();
        public bool IsTruncated { get; private set; }
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => innerStream.Flush();

        public override Task FlushAsync(CancellationToken cancellationToken) =>
            innerStream.FlushAsync(cancellationToken);

        public override void Write(byte[] buffer, int offset, int count)
        {
            innerStream.Write(buffer, offset, count);
            Capture(buffer.AsSpan(offset, count));
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            innerStream.Write(buffer);
            Capture(buffer);
        }

        public override async Task WriteAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken)
        {
            await innerStream.WriteAsync(buffer, offset, count, cancellationToken);
            Capture(buffer.AsSpan(offset, count));
        }

        public override async ValueTask WriteAsync(
            ReadOnlyMemory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            await innerStream.WriteAsync(buffer, cancellationToken);
            Capture(buffer.Span);
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _captured.Dispose();
            }

            base.Dispose(disposing);
        }

        private void Capture(ReadOnlySpan<byte> bytes)
        {
            var remaining = maxCaptureBytes - (int)_captured.Length;
            if (remaining > 0)
            {
                var bytesToCapture = Math.Min(remaining, bytes.Length);
                _captured.Write(bytes[..bytesToCapture]);
                IsTruncated |= bytesToCapture < bytes.Length;
            }
            else if (!bytes.IsEmpty)
            {
                IsTruncated = true;
            }
        }
    }
}
