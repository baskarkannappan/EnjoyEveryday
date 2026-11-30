using System;
using System.Threading;
using System.Threading.Tasks;
using EnjoyEveryday.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnjoyEveryday.Daycare.Web.Services;

/// <summary>
/// Background service that monitors daycare operating hours and automatically
/// performs the end-of-day closure at closing time (7:00 PM / 19:00).
/// Auto-closes any remaining active activities and marks checkout time for open attendances.
/// </summary>
public class DaycareEndOfDayBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DaycareEndOfDayBackgroundService> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _businessTimeZone;
    private DateTime? _lastExecutedDate;

    public DaycareEndOfDayBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<DaycareEndOfDayBackgroundService> logger,
        TimeProvider timeProvider,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _timeProvider = timeProvider;
        var tzId = configuration["Daycare:TimeZoneId"] ?? "Asia/Kolkata";
        _businessTimeZone = ResolveTimeZone(tzId);
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch
        {
            return TimeZoneInfo.Local;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DaycareEndOfDayBackgroundService started (TimeZone: {TimeZone}).", _businessTimeZone.Id);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var businessNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _businessTimeZone);
                var today = businessNow.Date;
                // Operating hours end at 7:00 PM (19:00). Closed between 7:00 PM and 7:00 AM.
                bool isDaycareClosed = businessNow.Hour >= 19 || businessNow.Hour < 7;

                if (isDaycareClosed && _lastExecutedDate != today)
                {
                    using var scope = _serviceProvider.CreateScope();
                    var endOfDayService = scope.ServiceProvider.GetRequiredService<IEndOfDayService>();

                    var summary = await endOfDayService.GetPendingSummaryAsync(date: today, cancellationToken: stoppingToken);
                    if (summary.TotalPendingCount > 0)
                    {
                        var eodTime = new TimeSpan(19, 0, 0); // 7:00 PM End of Day time
                        var report = await endOfDayService.ExecuteEndOfDayProcessAsync(
                            date: today,
                            checkoutTime: eodTime,
                            cancellationToken: stoppingToken);

                        _logger.LogInformation("Background End of Day Auto-Close executed: {Message}", report.Message);
                    }

                    _lastExecutedDate = today;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking or executing automatic end of day closure in background service.");
            }

            // Sleep 15 minutes between checks to avoid wasteful database polling
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}

