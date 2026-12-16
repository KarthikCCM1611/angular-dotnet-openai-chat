namespace ChatBackend.Logging;

public sealed class DailyChatAuditLogInitializer(
    IHostEnvironment environment,
    ILogger<DailyChatAuditLogInitializer> logger) : BackgroundService
{
    private static readonly TimeZoneInfo IndiaStandardTime =
        TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ChatAuditLog.EnsureCurrentDailyFileAsync(
                environment.ContentRootPath,
                logger);

            var nowInIndia = TimeZoneInfo.ConvertTime(
                DateTimeOffset.UtcNow,
                IndiaStandardTime);
            var nextMidnight = DateTime.SpecifyKind(
                nowInIndia.Date.AddDays(1),
                DateTimeKind.Unspecified);
            var nextMidnightUtc = TimeZoneInfo.ConvertTimeToUtc(
                nextMidnight,
                IndiaStandardTime);
            var delay = nextMidnightUtc - DateTime.UtcNow;

            await Task.Delay(
                delay > TimeSpan.Zero ? delay : TimeSpan.Zero,
                stoppingToken);
        }
    }
}
