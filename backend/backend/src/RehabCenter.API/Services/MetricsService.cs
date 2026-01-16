using Microsoft.EntityFrameworkCore;
using Prometheus;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для сбора бизнес-метрик для Prometheus
/// </summary>
public class MetricsService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MetricsService> _logger;
    private Timer? _timer;

    // Бизнес-метрики
    private static readonly Gauge PatientsTotal = Metrics
        .CreateGauge("rehabcenter_patients_total", "Общее количество пациентов");

    private static readonly Gauge PatientsInHospital = Metrics
        .CreateGauge("rehabcenter_patients_in_hospital", "Количество пациентов в стационаре");

    private static readonly Gauge BedsOccupancyRate = Metrics
        .CreateGauge("rehabcenter_beds_occupancy_rate", "Процент загрузки коечного фонда", new[] { "ward" });

    private static readonly Gauge CallRecordsTotal = Metrics
        .CreateGauge("rehabcenter_call_records_total", "Общее количество звонков");

    private static readonly Gauge CallRecordsByStatus = Metrics
        .CreateGauge("rehabcenter_call_records_by_status", "Количество звонков по статусам", new[] { "status" });

    private static readonly Gauge CommitteeAppointmentsTotal = Metrics
        .CreateGauge("rehabcenter_committee_appointments_total", "Общее количество записей на комиссии");

    private static readonly Gauge CommitteeAppointmentsByType = Metrics
        .CreateGauge("rehabcenter_committee_appointments_by_type", "Записи на комиссии по типам", new[] { "type", "floor" });

    private static readonly Gauge WaitingListEntriesTotal = Metrics
        .CreateGauge("rehabcenter_waiting_list_entries_total", "Количество записей в листе ожидания", new[] { "type", "priority" });

    private static readonly Gauge RehabilitationCoursesActive = Metrics
        .CreateGauge("rehabcenter_rehabilitation_courses_active", "Количество активных курсов реабилитации");

    private static readonly Gauge StaffActive = Metrics
        .CreateGauge("rehabcenter_staff_active", "Количество активных сотрудников");

    private static readonly Gauge MobileVisitsTotal = Metrics
        .CreateGauge("rehabcenter_mobile_visits_total", "Количество визитов мобильных бригад", new[] { "status" });

    public MetricsService(IServiceProvider serviceProvider, ILogger<MetricsService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MetricsService started");
        
        // Обновляем метрики каждые 30 секунд
        _timer = new Timer(UpdateMetrics, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MetricsService stopped");
        _timer?.Dispose();
        return Task.CompletedTask;
    }

    private void UpdateMetrics(object? state)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();

            // Пациенты
            var patientsTotal = context.Patients.Count(p => !p.IsDeleted);
            // Считаем пациентов, у которых есть активное размещение (нет даты выписки)
            var patientsInHospital = context.BedOccupancies
                .Where(o => !o.IsDeleted && o.DischargeDate == null)
                .Select(o => o.PatientId)
                .Distinct()
                .Count();
            
            PatientsTotal.Set(patientsTotal);
            PatientsInHospital.Set(patientsInHospital);

            // Загрузка коечного фонда
            var bedsByWard = context.Beds
                .Where(b => !b.IsDeleted)
                .GroupBy(b => b.Ward.Name)
                .Select(g => new
                {
                    WardName = g.Key ?? "unknown",
                    Total = g.Count(),
                    Occupied = g.Count(b => b.Status == Core.Enums.BedStatus.Occupied)
                })
                .ToList();

            foreach (var g in bedsByWard)
            {
                var rate = g.Total > 0 ? (double)g.Occupied / g.Total * 100 : 0;
                BedsOccupancyRate.WithLabels(g.WardName).Set(rate);
            }

            // Звонки (социальный мониторинг) - временно отключено до создания таблицы
            // var callRecordsTotal = context.CallRecords.Count(c => !c.IsDeleted);
            // CallRecordsTotal.Set(callRecordsTotal);

            // var callRecordsByStatus = context.CallRecords
            //     .Where(c => !c.IsDeleted)
            //     .GroupBy(c => c.Status)
            //     .ToList();

            // foreach (var statusGroup in callRecordsByStatus)
            // {
            //     CallRecordsByStatus.WithLabels(statusGroup.Key.ToString()).Set(statusGroup.Count());
            // }

            // Записи на комиссии
            try
            {
                var appointmentsTotal = context.CommitteeAppointments.Count(a => !a.IsDeleted);
                CommitteeAppointmentsTotal.Set(appointmentsTotal);

                // IMPORTANT (manual schema mode): project only needed columns to avoid selecting full entity
                // (full entity requires many columns/tables that may not exist yet)
                var appointmentsByType = context.CommitteeAppointments
                    .Where(a => !a.IsDeleted)
                    .Select(a => new { a.CommitteeType, a.Floor })
                    .GroupBy(a => new { a.CommitteeType, a.Floor })
                    .ToList();

                foreach (var typeGroup in appointmentsByType)
                {
                    CommitteeAppointmentsByType
                        .WithLabels(typeGroup.Key.CommitteeType.ToString(), typeGroup.Key.Floor.ToString())
                        .Set(typeGroup.Count());
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "CommitteeAppointments table not available yet");
            }

            // Лист ожидания
            try
            {
                // IMPORTANT (manual schema mode): project only needed columns to avoid selecting full entity
                var waitingListEntries = context.WaitingListEntries
                    .Where(w => !w.IsDeleted && w.IsActive)
                    .Select(w => new { w.CommitteeType, w.Priority })
                    .GroupBy(w => new { w.CommitteeType, w.Priority })
                    .ToList();

                foreach (var priorityGroup in waitingListEntries)
                {
                    WaitingListEntriesTotal
                        .WithLabels(priorityGroup.Key.CommitteeType.ToString(), priorityGroup.Key.Priority.ToString())
                        .Set(priorityGroup.Count());
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "WaitingListEntries table not available yet");
            }

            // Курсы реабилитации
            try
            {
                var activeCourses = context.RehabilitationCourses
                    .Count(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active);
                RehabilitationCoursesActive.Set(activeCourses);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "RehabilitationCourses table not available yet");
            }

            // Сотрудники
            try
            {
                var activeStaff = context.Staff.Count(s => !s.IsDeleted && s.IsActive);
                StaffActive.Set(activeStaff);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Staff table not available yet");
            }

            // Мобильные визиты (если есть таблица)
            try
            {
                // IMPORTANT (manual schema mode): project only needed columns to avoid selecting full entity
                var mobileVisits = context.Set<Core.Entities.MobileVisit>()
                    .Where(v => !v.IsDeleted)
                    .Select(v => new { v.Status })
                    .GroupBy(v => v.Status)
                    .ToList();

                foreach (var statusGroup in mobileVisits)
                {
                    MobileVisitsTotal.WithLabels(statusGroup.Key.ToString()).Set(statusGroup.Count());
                }
            }
            catch
            {
                // Таблица может не существовать
            }

            _logger.LogDebug("Business metrics updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating business metrics");
        }
    }
}

