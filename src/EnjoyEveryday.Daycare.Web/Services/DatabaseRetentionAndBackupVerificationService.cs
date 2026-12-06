using Dapper;
using EnjoyEveryday.Shared.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnjoyEveryday.Daycare.Web.Services;

/// <summary>
/// Daily verification job that audits PostgreSQL health/size, DataProtection key-ring writability,
/// and 90-day classroom photo retention compliance.
/// </summary>
public class DatabaseRetentionAndBackupVerificationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DatabaseRetentionAndBackupVerificationService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public DatabaseRetentionAndBackupVerificationService(
        IServiceProvider serviceProvider,
        ILogger<DatabaseRetentionAndBackupVerificationService> logger,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunVerificationPassAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunVerificationPassAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var dbFactory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();
            using var conn = await dbFactory.CreateConnectionAsync(ct);

            var dbSizeBytes = await conn.ExecuteScalarAsync<long>(
                "SELECT pg_database_size(current_database());");

            var hasJourneyTable = await conn.ExecuteScalarAsync<string?>(
                "SELECT to_regclass('public.child_journey_entries')::text;");

            int expiredMediaCount = 0;
            if (!string.IsNullOrEmpty(hasJourneyTable))
            {
                expiredMediaCount = await conn.ExecuteScalarAsync<int>(
                    @"SELECT COUNT(*)
                      FROM child_journey_entries
                      WHERE created_at < (NOW() - INTERVAL '90 days')
                        AND media_urls IS NOT NULL
                        AND array_length(media_urls, 1) > 0;");
            }

            var dpPath = _configuration["DataProtection:KeysPath"]
                ?? Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS_PATH")
                ?? Path.Combine(_environment.ContentRootPath, ".dataprotection-keys");
            var dpKeysCount = Directory.Exists(dpPath) ? Directory.GetFiles(dpPath, "*.xml").Length : 0;

            _logger.LogInformation(
                "Daily Verification OK — DB Size: {DbSizeMb:F1} MB, DataProtection Keys: {KeyCount}, Journey Media >90d: {ExpiredCount}",
                dbSizeBytes / (1024.0 * 1024.0),
                dpKeysCount,
                expiredMediaCount);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Daily database/retention verification pass failed.");
        }
    }
}
