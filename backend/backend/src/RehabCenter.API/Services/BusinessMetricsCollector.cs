using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Prometheus;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Enums;
using Dapper;
using System.Data;

namespace RehabCenter.API.Services;

/// <summary>
/// Background service для сбора бизнес-метрик для Prometheus
/// Оптимизирован для высоконагруженной системы (100+ пользователей)
/// Использует Dapper для максимальной производительности
/// </summary>
public class BusinessMetricsCollector : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BusinessMetricsCollector> _logger;
    
    // ⚡ Prometheus Gauges (текущие значения)
    private static readonly Gauge ActiveRehabCoursesCount = Metrics.CreateGauge(
        "rehab_active_courses_count",
        "Количество активных курсов реабилитации");
    
    private static readonly Gauge BedOccupancyPercentage = Metrics.CreateGauge(
        "rehab_bed_occupancy_percentage",
        "Процент занятости коек стационара");
    
    private static readonly Gauge UnexecutedOrdersRatio = Metrics.CreateGauge(
        "rehab_unexecuted_orders_ratio",
        "Процент невыполненных назначений на сегодня");
    
    // Дополнительные метрики для мониторинга
    private static readonly Gauge TotalPatientsCount = Metrics.CreateGauge(
        "rehab_total_patients_count",
        "Общее количество активных пациентов");
    
    private static readonly Gauge TodayAppointmentsCount = Metrics.CreateGauge(
        "rehab_today_appointments_count",
        "Количество назначений на сегодня");
    
    private static readonly Gauge PendingAppointmentsCount = Metrics.CreateGauge(
        "rehab_pending_appointments_count",
        "Количество запланированных назначений на сегодня");
    
    private static readonly Gauge ActiveStaffCount = Metrics.CreateGauge(
        "rehab_active_staff_count",
        "Количество активного персонала");
    
    private static readonly Gauge CriticalOrdersCount = Metrics.CreateGauge(
        "rehab_critical_orders_count",
        "Количество критических (STAT) назначений ожидающих выполнения");
    
    private static readonly Gauge AvailableBedsCount = Metrics.CreateGauge(
        "rehab_available_beds_count",
        "Количество доступных коек");

    public BusinessMetricsCollector(
        IServiceProvider serviceProvider,
        ILogger<BusinessMetricsCollector> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BusinessMetricsCollector started. Collection interval: 60 seconds");

        // Задержка перед первым запуском для инициализации системы
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CollectMetricsAsync(stoppingToken);
                
                // Ждем 60 секунд до следующего сбора
                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation, exit gracefully
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error collecting business metrics. Will retry in 60 seconds.");
                
                // Продолжаем работу даже при ошибках
                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }
        
        _logger.LogInformation("BusinessMetricsCollector stopped");
    }

    private async Task CollectMetricsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
        
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        
        try
        {
            // ⚡ Performance: Используем Dapper для максимальной скорости (без overhead EF Core)
            var connection = context.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken);
            }

            // 1. Активные курсы реабилитации
            var activeCourses = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) 
                  FROM rehab.rehabilitation_courses 
                  WHERE status = 1 AND is_deleted = false",
                commandTimeout: 10);
            
            ActiveRehabCoursesCount.Set(activeCourses);

            // 2. Занятость коек (оптимизировано)
            var bedStats = await connection.QueryFirstOrDefaultAsync<BedOccupancyStats>(
                @"SELECT 
                    COUNT(*) as TotalBeds,
                    COUNT(*) FILTER (WHERE status = 1) as OccupiedBeds
                  FROM scheduling.beds
                  WHERE is_deleted = false",
                commandTimeout: 10);
            
            if (bedStats != null && bedStats.TotalBeds > 0)
            {
                var occupancyPercentage = (double)bedStats.OccupiedBeds / bedStats.TotalBeds * 100;
                BedOccupancyPercentage.Set(occupancyPercentage);
                AvailableBedsCount.Set(bedStats.TotalBeds - bedStats.OccupiedBeds);
            }
            else
            {
                BedOccupancyPercentage.Set(0);
                AvailableBedsCount.Set(0);
            }

            // 3. Невыполненные назначения на сегодня (оптимизировано)
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);
            
            var orderStats = await connection.QueryFirstOrDefaultAsync<OrderStats>(
                @"SELECT 
                    COUNT(DISTINCT co.id) as TotalOrders,
                    COUNT(DISTINCT co.id) FILTER (WHERE oe.status IN (0, 3) OR oe.status IS NULL) as UnexecutedOrders
                  FROM clinical.clinical_orders co
                  LEFT JOIN clinical.order_executions oe ON co.id = oe.order_id AND oe.is_deleted = false
                  WHERE co.is_deleted = false 
                    AND co.start_date >= @Today 
                    AND co.start_date < @Tomorrow",
                new { Today = today, Tomorrow = tomorrow },
                commandTimeout: 10);
            
            if (orderStats != null && orderStats.TotalOrders > 0)
            {
                var unexecutedRatio = (double)orderStats.UnexecutedOrders / orderStats.TotalOrders * 100;
                UnexecutedOrdersRatio.Set(unexecutedRatio);
            }
            else
            {
                UnexecutedOrdersRatio.Set(0);
            }

            // 4. Общее количество пациентов
            var totalPatients = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM patient.patients WHERE is_deleted = false",
                commandTimeout: 10);
            
            TotalPatientsCount.Set(totalPatients);

            // 5. Назначения на сегодня
            var todayAppointments = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) 
                  FROM scheduling.appointments 
                  WHERE is_deleted = false 
                    AND scheduled_date_time >= @Today 
                    AND scheduled_date_time < @Tomorrow",
                new { Today = today, Tomorrow = tomorrow },
                commandTimeout: 10);
            
            TodayAppointmentsCount.Set(todayAppointments);

            // 6. Запланированные назначения на сегодня (статус Scheduled)
            var pendingAppointments = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) 
                  FROM scheduling.appointments 
                  WHERE is_deleted = false 
                    AND status = 1 
                    AND scheduled_date_time >= @Today 
                    AND scheduled_date_time < @Tomorrow",
                new { Today = today, Tomorrow = tomorrow },
                commandTimeout: 10);
            
            PendingAppointmentsCount.Set(pendingAppointments);

            // 7. Активный персонал
            var activeStaff = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) 
                  FROM staff.staff 
                  WHERE is_deleted = false AND is_active = true",
                commandTimeout: 10);
            
            ActiveStaffCount.Set(activeStaff);

            // 8. Критические назначения ожидающие выполнения
            var criticalOrders = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(DISTINCT co.id) 
                  FROM clinical.clinical_orders co
                  LEFT JOIN clinical.order_executions oe ON co.id = oe.order_id AND oe.is_deleted = false
                  WHERE co.is_deleted = false 
                    AND co.priority = 3  -- STAT priority
                    AND (oe.status IS NULL OR oe.status IN (0, 3)) -- Pending or Overdue
                    AND co.start_date <= @Now",
                new { Now = DateTime.UtcNow },
                commandTimeout: 10);
            
            CriticalOrdersCount.Set(criticalOrders);

            stopwatch.Stop();
            _logger.LogInformation(
                "Business metrics collected successfully in {ElapsedMs}ms: " +
                "ActiveCourses={ActiveCourses}, BedOccupancy={BedOccupancy}%, " +
                "UnexecutedOrders={UnexecutedOrders}%, Patients={Patients}, " +
                "TodayAppointments={TodayAppointments}, CriticalOrders={CriticalOrders}",
                stopwatch.ElapsedMilliseconds,
                activeCourses,
                bedStats?.TotalBeds > 0 ? Math.Round((double)bedStats.OccupiedBeds / bedStats.TotalBeds * 100, 2) : 0,
                orderStats?.TotalOrders > 0 ? Math.Round((double)orderStats.UnexecutedOrders / orderStats.TotalOrders * 100, 2) : 0,
                totalPatients,
                todayAppointments,
                criticalOrders);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to collect business metrics");
            throw;
        }
    }

    // DTOs для Dapper
    private class BedOccupancyStats
    {
        public int TotalBeds { get; set; }
        public int OccupiedBeds { get; set; }
    }

    private class OrderStats
    {
        public int TotalOrders { get; set; }
        public int UnexecutedOrders { get; set; }
    }
}


