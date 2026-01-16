using Hangfire;
using Hangfire.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Services;

/// <summary>
/// Фоновый сервис для обработки failed Hangfire jobs (Dead Letter Queue)
/// Отправляет алерты и логирует критичные ошибки
/// </summary>
public class FailedJobsProcessorBackgroundService : BackgroundService
{
    private readonly ILogger<FailedJobsProcessorBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);

    public FailedJobsProcessorBackgroundService(ILogger<FailedJobsProcessorBackgroundService> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessFailedJobsAsync(stoppingToken);
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в фоновом сервисе обработки failed jobs");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private async Task ProcessFailedJobsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var monitoringApi = JobStorage.Current.GetMonitoringApi();
            
            // Получаем failed jobs (Hangfire автоматически сохраняет их)
            // Используем MonitoringApi для получения статистики
            var statistics = monitoringApi.GetStatistics();
            
            if (statistics.Failed > 0)
            {
                _logger.LogWarning(
                    "Found {Count} failed Hangfire jobs. Check Hangfire Dashboard for details.",
                    statistics.Failed);

                // TODO: Интегрировать с системой алертов (Prometheus/Alertmanager)
                // Можно отправить уведомление администратору для критичных jobs
                // Пример: await SendAlertToAdminAsync(statistics.Failed);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing failed jobs");
        }
    }
}

