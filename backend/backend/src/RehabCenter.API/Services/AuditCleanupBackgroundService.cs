using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Services;

/// <summary>
/// Фоновый сервис для автоматической очистки старых записей аудита
/// Соответствие FZ-152: хранение логов не менее 5 лет (1825 дней)
/// </summary>
public class AuditCleanupBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AuditCleanupBackgroundService> _logger;
    private readonly IConfiguration _configuration;
    private readonly TimeSpan _cleanupInterval;
    private readonly int _retentionDays; // Период хранения (5 лет = 1825 дней)
    private readonly int _archiveAfterDays; // Архивация после 1 года (365 дней)

    public AuditCleanupBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<AuditCleanupBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
        
        // Читаем настройки из конфигурации
        _retentionDays = _configuration.GetValue<int>("Audit:RetentionDays", 1825); // 5 лет по умолчанию
        _archiveAfterDays = _configuration.GetValue<int>("Audit:ArchiveAfterDays", 365); // 1 год для архивации
        var cleanupIntervalDays = _configuration.GetValue<int>("Audit:CleanupIntervalDays", 30);
        _cleanupInterval = TimeSpan.FromDays(cleanupIntervalDays);
        
        _logger.LogInformation(
            "AuditCleanupBackgroundService инициализирован: RetentionDays={RetentionDays} ({Years} лет), ArchiveAfterDays={ArchiveAfterDays}, CleanupInterval={Interval}",
            _retentionDays, Math.Round(_retentionDays / 365.0, 1), _archiveAfterDays, _cleanupInterval);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // При первом запуске проверяем и создаем партиции
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var partitionService = scope.ServiceProvider.GetService<AuditPartitionManagementService>();
            if (partitionService != null)
            {
                await partitionService.EnsurePartitionsExistAsync(stoppingToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось проверить партиции при старте, продолжаем работу");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Проверяем и создаем партиции перед очисткой
                using var scope = _serviceProvider.CreateScope();
                var partitionService = scope.ServiceProvider.GetService<AuditPartitionManagementService>();
                if (partitionService != null)
                {
                    await partitionService.EnsurePartitionsExistAsync(stoppingToken);
                    await partitionService.DropOldPartitionsAsync(stoppingToken);
                }

                await CleanupOldAuditLogsAsync(stoppingToken);
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в фоновом сервисе очистки аудита");
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken); // Повтор через час при ошибке
            }
        }
    }

    private async Task CleanupOldAuditLogsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
        var context = scope.ServiceProvider.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>();
        
        try
        {
            var now = DateTime.UtcNow;
            var archiveCutoffDate = now.AddDays(-_archiveAfterDays);
            var deleteCutoffDate = now.AddDays(-_retentionDays);
            
            // Шаг 1: Архивирование логов старше 1 года, но младше 5 лет
            // Примечание: В текущей реализации архивирование не реализовано (требует отдельной таблицы),
            // поэтому просто логируем информацию. Удаление происходит только для логов старше 5 лет.
            
            var logsToArchive = await context.AuditLogs
                .Where(log => log.Timestamp < archiveCutoffDate && log.Timestamp >= deleteCutoffDate)
                .CountAsync(cancellationToken);
            
            if (logsToArchive > 0)
            {
                _logger.LogInformation(
                    "Найдено {Count} записей для архивации (от {ArchiveDays} до {RetentionDays} дней). " +
                    "Примечание: Архивация в отдельную таблицу не реализована, записи остаются в основной таблице до истечения срока хранения.",
                    logsToArchive, _archiveAfterDays, _retentionDays);
            }
            
            // Шаг 2: Удаление логов старше периода хранения (5 лет)
            var deletedCount = await auditService.CleanupOldAuditLogsAsync(_retentionDays, cancellationToken);
            
            if (deletedCount > 0)
            {
                _logger.LogInformation(
                    "Автоматическая очистка: удалено {Count} старых записей аудита (старше {RetentionDays} дней / {Years} лет). " +
                    "Соответствие FZ-152: логи хранятся не менее 5 лет.",
                    deletedCount, _retentionDays, Math.Round(_retentionDays / 365.0, 1));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при очистке логов аудита");
            throw;
        }
    }
}





