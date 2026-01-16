using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;
using Prometheus;
using System.Diagnostics;

namespace RehabCenter.API.Services;

/// <summary>
/// Фоновый сервис для периодического обновления Materialized Views
/// Обновляет DashboardStats каждые 5 минут и ScheduleAppointmentsView каждую минуту
/// ✅ PRODUCTION READY: Метрики Prometheus для мониторинга
/// </summary>
public class MaterializedViewRefreshService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MaterializedViewRefreshService> _logger;
    private readonly TimeSpan _dashboardRefreshInterval = TimeSpan.FromMinutes(5);
    private readonly TimeSpan _scheduleRefreshInterval = TimeSpan.FromMinutes(1);

    // ✅ PRODUCTION READY: Prometheus метрики
    private static readonly Histogram MatViewRefreshDuration = Metrics
        .CreateHistogram("mat_view_refresh_duration_seconds", 
            "Время обновления Materialized View в секундах", 
            new HistogramConfiguration
            {
                LabelNames = new[] { "view_name" }
            });
    
    private static readonly Counter MatViewRefreshErrorsTotal = Metrics
        .CreateCounter("mat_view_refresh_errors_total", 
            "Общее количество ошибок при обновлении Materialized Views",
            new CounterConfiguration
            {
                LabelNames = new[] { "view_name" }
            });
    
    private static readonly Counter MatViewRefreshSuccessTotal = Metrics
        .CreateCounter("mat_view_refresh_success_total",
            "Общее количество успешных обновлений Materialized Views",
            new CounterConfiguration
            {
                LabelNames = new[] { "view_name" }
            });

    public MaterializedViewRefreshService(
        IServiceProvider serviceProvider,
        ILogger<MaterializedViewRefreshService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MaterializedViewRefreshService запущен");

        var dashboardRefreshTask = RefreshDashboardStatsAsync(stoppingToken);
        var scheduleRefreshTask = RefreshScheduleViewAsync(stoppingToken);

        await Task.WhenAll(dashboardRefreshTask, scheduleRefreshTask);
    }

    private async Task RefreshDashboardStatsAsync(CancellationToken cancellationToken)
    {
        const string viewName = "DashboardStats";
        
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_dashboardRefreshInterval, cancellationToken);
                
                // ✅ PRODUCTION READY: Измеряем время обновления
                var stopwatch = Stopwatch.StartNew();
                
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                
                await context.Database.ExecuteSqlRawAsync(
                    "SELECT public.refresh_dashboard_stats();",
                    cancellationToken);
                
                stopwatch.Stop();
                
                // ✅ PRODUCTION READY: Обновляем метрики
                MatViewRefreshDuration.WithLabels(viewName).Observe(stopwatch.Elapsed.TotalSeconds);
                MatViewRefreshSuccessTotal.WithLabels(viewName).Inc();
                
                _logger.LogDebug("DashboardStats Materialized View обновлен за {Duration}ms", 
                    stopwatch.ElapsedMilliseconds);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                // ✅ PRODUCTION READY: Увеличиваем счетчик ошибок
                MatViewRefreshErrorsTotal.WithLabels(viewName).Inc();
                _logger.LogError(ex, "Ошибка при обновлении DashboardStats");
                await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
            }
        }
    }

    private async Task RefreshScheduleViewAsync(CancellationToken cancellationToken)
    {
        const string viewName = "ScheduleAppointmentsView";
        
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_scheduleRefreshInterval, cancellationToken);
                
                // ✅ PRODUCTION READY: Измеряем время обновления
                var stopwatch = Stopwatch.StartNew();
                
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                
                await context.Database.ExecuteSqlRawAsync(
                    "SELECT public.refresh_schedule_view();",
                    cancellationToken);
                
                stopwatch.Stop();
                
                // ✅ PRODUCTION READY: Обновляем метрики
                MatViewRefreshDuration.WithLabels(viewName).Observe(stopwatch.Elapsed.TotalSeconds);
                MatViewRefreshSuccessTotal.WithLabels(viewName).Inc();
                
                _logger.LogDebug("ScheduleAppointmentsView Materialized View обновлен за {Duration}ms", 
                    stopwatch.ElapsedMilliseconds);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                // ✅ PRODUCTION READY: Увеличиваем счетчик ошибок
                MatViewRefreshErrorsTotal.WithLabels(viewName).Inc();
                _logger.LogError(ex, "Ошибка при обновлении ScheduleAppointmentsView");
                await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Остановка MaterializedViewRefreshService...");
        await base.StopAsync(cancellationToken);
    }
}

