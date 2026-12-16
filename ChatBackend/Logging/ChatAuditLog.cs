using System.Text;
using System.Text.Json;
using System.Globalization;

namespace ChatBackend.Logging;

internal static class ChatAuditLog
{
    private static readonly TimeZoneInfo IndiaStandardTime =
        TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
    private static readonly SemaphoreSlim FileLock = new(1, 1);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    public static async Task WriteAsync(
        string contentRootPath,
        object entry,
        ILogger logger)
    {
        await FileLock.WaitAsync();
        var logPath = string.Empty;

        try
        {
            logPath = GetDailyLogPath(contentRootPath);
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            var text = $"{JsonSerializer.Serialize(entry, SerializerOptions)}{Environment.NewLine}---{Environment.NewLine}";
            await File.AppendAllTextAsync(logPath, text, Utf8WithoutBom);
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not write the chat audit log to {LogPath}.", logPath);
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Could not write the chat audit log to {LogPath}.", logPath);
        }
        finally
        {
            FileLock.Release();
        }
    }

    public static async Task EnsureCurrentDailyFileAsync(
        string contentRootPath,
        ILogger logger)
    {
        await FileLock.WaitAsync();

        try
        {
            var logPath = GetDailyLogPath(contentRootPath);
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

            if (!File.Exists(logPath))
            {
                using var _ = File.Create(logPath);
                logger.LogInformation("Created daily chat audit log {LogPath}.", logPath);
            }
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not create the daily chat audit log.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Could not create the daily chat audit log.");
        }
        finally
        {
            FileLock.Release();
        }
    }

    private static string GetDailyLogPath(string contentRootPath)
    {
        var indiaDate = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, IndiaStandardTime).DateTime);
        var dateText = indiaDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return Path.Combine(contentRootPath, "Logs", $"chat-log-{dateText}.txt");
    }
}
