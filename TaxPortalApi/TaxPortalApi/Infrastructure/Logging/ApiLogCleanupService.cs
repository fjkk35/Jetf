using System.Globalization;

namespace TaxPortalApi.Infrastructure.Logging;

internal sealed class ApiLogCleanupService(
    string logDirectory,
    int retentionDays,
    TimeProvider timeProvider,
    ILogger<ApiLogCleanupService> logger) : BackgroundService
{
    private static readonly EnumerationOptions LogEntries = new()
    {
        AttributesToSkip = FileAttributes.ReparsePoint,
        MatchCasing = MatchCasing.CaseInsensitive,
        IgnoreInaccessible = false
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1), timeProvider);

        do
        {
            DeleteExpiredLogs(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private void DeleteExpiredLogs(CancellationToken stoppingToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var cutoffDay = today.DayNumber - retentionDays;
        var logRoot = new DirectoryInfo(logDirectory);
        if (!logRoot.Exists)
        {
            return;
        }

        try
        {
            foreach (var dayDirectory in logRoot.EnumerateDirectories("*", LogEntries))
            {
                stoppingToken.ThrowIfCancellationRequested();
                if (DateOnly.TryParseExact(dayDirectory.Name, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var logDate) && logDate.DayNumber < cutoffDay)
                {
                    DeleteLogsForDay(dayDirectory, stoppingToken);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "無法讀取日誌目錄 {LogDirectory}", logDirectory);
        }
    }

    private void DeleteLogsForDay(DirectoryInfo dayDirectory, CancellationToken stoppingToken)
    {
        try
        {
            // 日期資料夾內依等級再分 Debug、Error 等子資料夾。
            foreach (var levelDirectory in dayDirectory.GetDirectories("*", LogEntries))
            {
                DeleteLogsForDay(levelDirectory, stoppingToken);
            }

            foreach (var file in dayDirectory.EnumerateFiles("*.log", LogEntries))
            {
                stoppingToken.ThrowIfCancellationRequested();

                try
                {
                    file.Delete();
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    logger.LogWarning(exception, "無法刪除已過期的日誌 {LogFile}", file.FullName);
                }
            }

            if (!dayDirectory.EnumerateFileSystemInfos().Any())
            {
                dayDirectory.Delete();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "無法清理過期的日誌目錄 {LogDirectory}", dayDirectory.FullName);
        }
    }
}
