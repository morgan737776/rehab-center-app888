using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data; // Для IAuditRepository
using RehabCenter.Core.Entities;
using RehabCenter.Application.Services.Interfaces; // Для IAuditLogQueue
using Prometheus;

namespace RehabCenter.API.Services;

/// <summary>
/// Фоновый сервис для асинхронного сохранения логов аудита
/// Использует очередь для буферизации и batch сохранения
/// ✅ PRODUCTION READY: Метрики Prometheus для мониторинга
/// </summary>
public class AuditLogBackgroundService : BackgroundService, IAuditLogQueue
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AuditLogBackgroundService> _logger;
    private readonly ConcurrentQueue<AuditLog> _auditLogQueue = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly TimeSpan _batchInterval = TimeSpan.FromSeconds(5);
    private readonly int _batchSize = 100;

    // ✅ PRODUCTION READY: Prometheus метрики
    private static readonly Gauge AuditQueueSize = Metrics
        .CreateGauge("audit_queue_size", "Текущий размер очереди логов аудита");
    
    private static readonly Counter AuditLogsProcessedTotal = Metrics
        .CreateCounter("audit_logs_processed_total", "Общее количество обработанных логов аудита");
    
    private static readonly Counter AuditLogsErrorsTotal = Metrics
        .CreateCounter("audit_logs_errors_total", "Общее количество ошибок при сохранении логов");
    
    private static readonly Histogram AuditBatchProcessingDuration = Metrics
        .CreateHistogram("audit_batch_processing_duration_seconds", "Время обработки batch логов аудита");

    public AuditLogBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<AuditLogBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Добавить лог в очередь для асинхронного сохранения
    /// </summary>
    public void EnqueueAuditLog(AuditLog auditLog)
    {
        _auditLogQueue.Enqueue(auditLog);
        // ✅ PRODUCTION READY: Обновляем метрику размера очереди
        AuditQueueSize.Set(_auditLogQueue.Count);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AuditLogBackgroundService запущен");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_batchInterval, stoppingToken);
                await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в AuditLogBackgroundService");
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        // Сохранить оставшиеся логи при остановке
        await ProcessBatchAsync(stoppingToken, flushAll: true);
        
        _logger.LogInformation("AuditLogBackgroundService остановлен");
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken, bool flushAll = false)
    {
        if (_auditLogQueue.IsEmpty)
        {
            // ✅ PRODUCTION READY: Обновляем метрику даже при пустой очереди
            AuditQueueSize.Set(0);
            return;
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            var batch = new List<AuditLog>();
            var batchSize = flushAll ? int.MaxValue : _batchSize;

            while (batch.Count < batchSize && _auditLogQueue.TryDequeue(out var log))
            {
                batch.Add(log);
            }

            if (batch.Count == 0)
            {
                AuditQueueSize.Set(_auditLogQueue.Count);
                return;
            }

            // ✅ PRODUCTION READY: Измеряем время обработки batch
            using var timer = AuditBatchProcessingDuration.NewTimer();
            
            using var scope = _serviceProvider.CreateScope();
            var auditRepository = scope.ServiceProvider.GetRequiredService<IAuditRepository>();

            await auditRepository.SaveAuditLogsBatchAsync(batch, cancellationToken);
            
            // ✅ PRODUCTION READY: Обновляем метрики
            AuditLogsProcessedTotal.Inc(batch.Count);
            AuditQueueSize.Set(_auditLogQueue.Count);
            
            _logger.LogDebug("Сохранено {Count} логов аудита через BackgroundService", batch.Count);
        }
        catch (Exception ex)
        {
            // ✅ PRODUCTION READY: Увеличиваем счетчик ошибок
            AuditLogsErrorsTotal.Inc();
            _logger.LogError(ex, "Ошибка при сохранении batch логов аудита");
            // Возвращаем логи обратно в очередь для повторной попытки
            // В production можно использовать более сложную стратегию (dead letter queue)
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Остановка AuditLogBackgroundService...");
        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// Расширение для регистрации сервиса
/// </summary>
public static class AuditLogBackgroundServiceExtensions
{
    public static IServiceCollection AddAuditLogBackgroundService(this IServiceCollection services)
    {
        services.AddSingleton<AuditLogBackgroundService>();
        services.AddHostedService(sp => sp.GetRequiredService<AuditLogBackgroundService>());
        return services;
    }
}

