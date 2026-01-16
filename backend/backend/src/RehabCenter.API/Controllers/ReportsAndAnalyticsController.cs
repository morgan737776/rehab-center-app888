using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Объединенный контроллер для отчетов и аналитики
/// Предоставляет единый API для всех отчетно-аналитических функций системы
/// </summary>
[ApiController]
[Route("api/reports-analytics")]
[Authorize(Roles = "Admin,HeadOfDepartment,ChiefPhysician,Manager")]
public class ReportsAndAnalyticsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IReportExportService _exportService;
    private readonly IExportService _dataExportService;
    private readonly IAuditService _auditService;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ReportsAndAnalyticsController> _logger;

    public ReportsAndAnalyticsController(
        RehabCenterDbContext context,
        IReportExportService exportService,
        IExportService dataExportService,
        IAuditService auditService,
        ICacheService cache,
        IConfiguration configuration,
        ILogger<ReportsAndAnalyticsController> logger)
    {
        _context = context;
        _exportService = exportService;
        _dataExportService = dataExportService;
        _auditService = auditService;
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
    }

    #region Обзор и сводная аналитика

    /// <summary>
    /// Обзор аналитики (сводная информация по всем параметрам системы)
    /// </summary>
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var cacheKey = $"reports-analytics:overview:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }

            // Основные показатели
            var totalPatients = await _context.Patients
                .AsNoTracking()
                .CountAsync(p => !p.IsDeleted);
            var activePatients = await _context.RehabilitationCourses
                .AsNoTracking()
                .CountAsync(c => !c.IsDeleted && c.Status == CourseStatus.Active);
            
            var totalAppointments = await _context.Appointments
                .AsNoTracking()
                .CountAsync(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end);
            
            var completedAppointments = await _context.Appointments
                .AsNoTracking()
                .CountAsync(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end &&
                               a.Status == AppointmentStatus.Completed);

            // Статистика по типам услуг
            var appointmentsWithServices = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= start && 
                           a.ScheduledDateTime <= end &&
                           a.Service != null)
                .ToListAsync();

            var medicalAppointments = appointmentsWithServices
                .Where(a => a.Service!.ServiceType == ServiceType.Medical)
                .ToList();
            var socialAppointments = appointmentsWithServices
                .Where(a => a.Service!.ServiceType == ServiceType.Social)
                .ToList();

            var uniquePatientsMedical = medicalAppointments
                .Where(a => a.PatientId != null)
                .Select(a => a.PatientId)
                .Distinct()
                .Count();
            var uniquePatientsSocial = socialAppointments
                .Where(a => a.PatientId != null)
                .Select(a => a.PatientId)
                .Distinct()
                .Count();

            // Финансовые показатели
            var totalRevenue = await _context.Invoices
                .AsNoTracking()
                .Where(i => !i.IsDeleted && 
                           i.IssueDate >= start && 
                           i.IssueDate <= end &&
                           (i.Status == InvoiceStatus.Paid || 
                            i.Status == InvoiceStatus.Issued ||
                            i.Status == InvoiceStatus.PartiallyPaid))
                .SumAsync(i => i.TotalAmount);

            // Статистика по кроватям
            var totalBeds = await _context.Beds
                .AsNoTracking()
                .CountAsync(b => !b.IsDeleted);
            var occupiedBeds = await _context.Beds
                .AsNoTracking()
                .CountAsync(b => !b.IsDeleted && b.Status == BedStatus.Occupied);

            var result = new
            {
                Patients = new
                {
                    Total = totalPatients,
                    Active = activePatients
                },
                Appointments = new
                {
                    Total = totalAppointments,
                    Completed = completedAppointments,
                    CompletionRate = totalAppointments > 0 
                        ? Math.Round((double)completedAppointments / totalAppointments * 100, 2) 
                        : 0,
                    MedicalServicesCount = medicalAppointments.Count,
                    SocialServicesCount = socialAppointments.Count,
                    UniquePatientsMedicalServices = uniquePatientsMedical,
                    UniquePatientsSocialServices = uniquePatientsSocial
                },
                Financial = new
                {
                    TotalRevenue = totalRevenue
                },
                Beds = new
                {
                    Total = totalBeds,
                    Occupied = occupiedBeds,
                    Available = totalBeds - occupiedBeds,
                    OccupancyRate = totalBeds > 0 
                        ? Math.Round((double)occupiedBeds / totalBeds * 100, 2) 
                        : 0
                },
                Period = new
                {
                    Start = start,
                    End = end
                }
            };

            var ttlMinutes = _configuration.GetValue<int>("Cache:AnalyticsTTLMinutes", 30);
            await _cache.SetWithTagsAsync(
                cacheKey,
                result,
                new[] { "reports-analytics", "overview" },
                TimeSpan.FromMinutes(ttlMinutes));

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении обзора аналитики", error = ex.Message });
        }
    }

    #endregion

    #region Отчеты по стационару

    /// <summary>
    /// Статистика по стационару (койкам)
    /// </summary>
    [HttpGet("inpatient/statistics")]
    public async Task<IActionResult> GetBedStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-3);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var occupancies = await _context.BedOccupancies
            .Where(bo => !bo.IsDeleted && 
                        bo.AdmissionDate >= start && 
                        bo.AdmissionDate <= end)
            .Include(bo => bo.Bed)
                .ThenInclude(b => b.Ward)
            .ToListAsync();

        var result = new
        {
            TotalAdmissions = occupancies.Count,
            CurrentOccupancy = await _context.BedOccupancies
                .CountAsync(bo => !bo.IsDeleted && bo.DischargeDate == null),
            AverageLengthOfStay = occupancies
                .Where(bo => bo.DischargeDate.HasValue)
                .Select(bo => (bo.DischargeDate!.Value - bo.AdmissionDate).TotalDays)
                .DefaultIfEmpty(0)
                .Average(),
            BedTurnover = occupancies
                .Where(bo => bo.DischargeDate.HasValue)
                .GroupBy(bo => bo.BedId)
                .Select(g => g.Count())
                .DefaultIfEmpty(0)
                .Average(),
            ByWard = occupancies
                .GroupBy(bo => bo.Bed.Ward.Name)
                .Select(g => new
                {
                    WardName = g.Key,
                    TotalAdmissions = g.Count(),
                    AverageLengthOfStay = g
                        .Where(bo => bo.DischargeDate.HasValue)
                        .Select(bo => (bo.DischargeDate!.Value - bo.AdmissionDate).TotalDays)
                        .DefaultIfEmpty(0)
                        .Average()
                })
                .OrderByDescending(w => w.TotalAdmissions)
                .ToList()
        };

        return Ok(result);
    }

    /// <summary>
    /// Детальная статистика стационара
    /// </summary>
    [HttpGet("inpatient/detailed")]
    public async Task<IActionResult> GetDetailedBedStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-3);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var maxDays = 365;
            if ((end - start).TotalDays > maxDays)
            {
                start = end.AddDays(-maxDays);
            }

            var occupancies = await _context.BedOccupancies
                .Where(bo => !bo.IsDeleted && 
                            bo.AdmissionDate >= start && 
                            bo.AdmissionDate <= end)
                .Include(bo => bo.Bed)
                    .ThenInclude(b => b.Ward)
                .Include(bo => bo.Patient)
                .ToListAsync();

            var beds = await _context.Beds
                .Where(b => !b.IsDeleted)
                .Include(b => b.Ward)
                .Include(b => b.Occupancies)
                .ToListAsync();

            var dailyOccupancy = new List<object>();
            var currentDate = DateTimeHelper.GetDateUtc(start);
            var reportEndDate = DateTimeHelper.GetDateUtc(end);
            var totalBeds = beds.Count;
            
            var allOccupancies = await _context.BedOccupancies
                .Where(bo => !bo.IsDeleted)
                .Select(bo => new { bo.AdmissionDate, bo.DischargeDate })
                .ToListAsync();

            while (currentDate <= reportEndDate)
            {
                var occupied = allOccupancies
                    .Count(bo => DateTimeHelper.GetDateUtc(bo.AdmissionDate) <= currentDate && 
                                (bo.DischargeDate == null || DateTimeHelper.GetDateUtc(bo.DischargeDate.Value) >= currentDate));
                
                dailyOccupancy.Add(new
                {
                    date = currentDate.ToString("yyyy-MM-dd"),
                    occupied,
                    available = Math.Max(0, totalBeds - occupied)
                });
                currentDate = currentDate.AddDays(1);
            }

            var bedsByWard = beds
                .Where(b => b.Ward != null)
                .GroupBy(b => b.Ward!.Name)
                .Select(g => new
                {
                    wardName = g.Key,
                    totalBeds = g.Count(),
                    occupied = g.Count(b => b.Occupancies != null && b.Occupancies.Any(bo => !bo.IsDeleted && bo.DischargeDate == null)),
                    turnover = g.SelectMany(b => b.Occupancies ?? Enumerable.Empty<BedOccupancy>())
                        .Where(bo => !bo.IsDeleted && bo.DischargeDate.HasValue)
                        .Count() / (double)Math.Max(g.Count(), 1)
                })
                .ToList();

            var lengthOfStayDistribution = occupancies
                .Where(bo => bo.DischargeDate.HasValue)
                .Select(bo => (bo.DischargeDate!.Value - bo.AdmissionDate).TotalDays)
                .GroupBy(days =>
                {
                    if (days <= 7) return "1-7 дней";
                    if (days <= 14) return "8-14 дней";
                    if (days <= 30) return "15-30 дней";
                    return "Более 30 дней";
                })
                .Select(g => new
                {
                    range = g.Key,
                    count = g.Count()
                })
                .ToList();

            var result = new
            {
                dailyOccupancy,
                bedsByWard,
                lengthOfStayDistribution
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка при получении статистики: {ex.Message}", details = ex.StackTrace });
        }
    }

    #endregion

    #region Отчеты по пациентам

    /// <summary>
    /// Статистика по пациентам
    /// </summary>
    [HttpGet("patients/statistics")]
    public async Task<IActionResult> GetPatientsStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var totalPatients = await _context.Patients.CountAsync(p => !p.IsDeleted);

        var courses = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted &&
                       c.StartDate >= start &&
                       c.StartDate <= end)
            .ToListAsync();

        var activeCourses = await _context.RehabilitationCourses
            .CountAsync(c => !c.IsDeleted && c.Status == CourseStatus.Active);

        var completedCourses = courses.Count(c => c.Status == CourseStatus.Completed);

        var result = new
        {
            totalPatients,
            activeCourses,
            completedCourses,
            totalCourses = courses.Count
        };

        return Ok(result);
    }

    /// <summary>
    /// Прогресс пациентов
    /// </summary>
    [HttpGet("patients/progress")]
    public async Task<IActionResult> GetPatientProgress([FromQuery] Guid? patientId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var query = _context.Patients
            .Where(p => !p.IsDeleted)
            .Include(p => p.ProgressMetrics.Where(m => !m.IsDeleted && 
                                                      m.MeasurementDate >= start && 
                                                      m.MeasurementDate <= end))
            .AsQueryable();

        if (patientId.HasValue)
            query = query.Where(p => p.Id == patientId.Value);

        var patients = await query.ToListAsync();

        var result = patients.Select(p => new
        {
            PatientId = p.Id,
            PatientName = $"{p.LastName} {p.FirstName} {p.MiddleName ?? ""}".Trim(),
            TotalMetrics = p.ProgressMetrics.Count,
            BaselineMetrics = p.ProgressMetrics.Where(m => m.IsBaseline).ToList(),
            EndlineMetrics = p.ProgressMetrics.Where(m => m.IsEndline).ToList(),
            ProgressMetrics = p.ProgressMetrics
                .OrderBy(m => m.MeasurementDate)
                .Select(m => new
                {
                    m.MeasurementDate,
                    m.MetricType,
                    m.VASScore,
                    m.SixMinuteWalkDistance,
                    m.BarthelIndex,
                    m.FIMScore,
                    m.IsBaseline,
                    m.IsEndline
                })
                .ToList()
        });

        return Ok(result);
    }

    /// <summary>
    /// Пациенты с риском прерывания курса
    /// </summary>
    [HttpGet("patients/risk")]
    public async Task<IActionResult> GetRiskPatients()
    {
        var activeCourses = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted && c.Status == CourseStatus.Active)
            .Include(c => c.Patient)
                .ThenInclude(p => p.ProgressMetrics.Where(m => !m.IsDeleted && m.IsBaseline))
            .Include(c => c.RehabProgram)
            .Include(c => c.Appointments.Where(a => !a.IsDeleted))
            .ToListAsync();

        var riskPatients = activeCourses
            .Select(c => new
            {
                CourseId = c.Id,
                PatientId = c.PatientId,
                PatientName = $"{c.Patient.LastName} {c.Patient.FirstName}".Trim(),
                ProgramName = c.RehabProgram?.Name ?? "Не указано",
                StartDate = c.StartDate,
                ExpectedEndDate = c.PlannedEndDate ?? c.StartDate.AddDays(30),
                DaysSinceStart = (DateTime.UtcNow - c.StartDate).TotalDays,
                NoShowCount = c.Appointments.Count(a => !a.IsDeleted && a.Status == AppointmentStatus.NoShow),
                HasBaselineMetrics = c.Patient.ProgressMetrics.Any(m => m.IsBaseline),
                RiskScore = CalculateRiskScore(c),
                RiskLevel = GetRiskLevel(CalculateRiskScore(c)),
                Recommendations = GetRecommendations(c)
            })
            .Where(r => r.RiskScore > 30)
            .OrderByDescending(r => r.RiskScore)
            .ToList();

        return Ok(riskPatients);
    }

    #endregion

    #region Отчеты по персоналу

    /// <summary>
    /// Загрузка персонала
    /// </summary>
    [HttpGet("staff/workload")]
    public async Task<IActionResult> GetStaffWorkload([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        // Обрабатываем даты: если передана только дата (без времени), включаем весь день
        var start = startDate.HasValue 
            ? DateTimeHelper.ToUtc(startDate.Value).Date 
            : DateTime.UtcNow.AddMonths(-1).Date;
        
        var end = endDate.HasValue 
            ? DateTimeHelper.ToUtc(endDate.Value).Date.AddDays(1).AddTicks(-1) 
            : DateTime.UtcNow.Date.AddDays(1).AddTicks(-1);

        // Загружаем всех активных сотрудников
        var staffList = await _context.Staff
            .Where(s => !s.IsDeleted && s.IsActive)
            .ToListAsync();

        if (!staffList.Any())
        {
            return Ok(new List<object>());
        }

        // Загружаем все назначения за период для этих сотрудников
        var staffIds = staffList.Select(s => s.Id).ToList();
        
        // Сначала проверяем, есть ли вообще назначения в базе за этот период
        var allAppointmentsInPeriod = await _context.Appointments
            .Where(a => !a.IsDeleted && 
                       a.ScheduledDateTime >= start && 
                       a.ScheduledDateTime <= end)
            .CountAsync();
        
        // Загружаем назначения для сотрудников
        var appointments = await _context.Appointments
            .Where(a => !a.IsDeleted && 
                       a.ScheduledDateTime >= start && 
                       a.ScheduledDateTime <= end &&
                       staffIds.Contains(a.StaffId))
            .ToListAsync();

        // Группируем назначения по сотрудникам и вычисляем статистику
        var staffWorkload = staffList.Select(s =>
        {
            var staffAppointments = appointments
                .Where(a => a.StaffId == s.Id)
                .ToList();

            var totalAppointments = staffAppointments
                .Count(a => a.Status != AppointmentStatus.Cancelled);

            var completedAppointments = staffAppointments
                .Count(a => a.Status == AppointmentStatus.Completed);

            var totalHours = staffAppointments
                .Where(a => a.Status == AppointmentStatus.Completed)
                .Sum(a => (double)a.DurationMinutes / 60);

            var noShowCount = staffAppointments
                .Count(a => a.Status == AppointmentStatus.NoShow);

            return new
            {
                StaffId = s.Id,
                StaffName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                s.Position,
                TotalAppointments = totalAppointments,
                CompletedAppointments = completedAppointments,
                TotalHours = totalHours,
                NoShowCount = noShowCount
            };
        })
        .OrderByDescending(s => s.TotalAppointments)
        .ThenBy(s => s.StaffName)
        .ToList();

        return Ok(staffWorkload);
    }

    /// <summary>
    /// Детальная статистика по сотрудникам
    /// </summary>
    [HttpGet("staff/detailed")]
    public async Task<IActionResult> GetDetailedStaffStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var appointments = await _context.Appointments
            .Where(a => !a.IsDeleted && 
                       a.ScheduledDateTime >= start && 
                       a.ScheduledDateTime <= end)
            .Include(a => a.Staff)
            .ToListAsync();

        var totalSlots = appointments.Count;
        var completedSlots = appointments.Count(a => a.Status == AppointmentStatus.Completed);
        var averageUtilization = totalSlots > 0 ? (completedSlots / (double)totalSlots) * 100 : 0;

        var peakUtilization = appointments
            .GroupBy(a => DateTimeHelper.GetDateUtc(a.ScheduledDateTime))
            .Select(g => (g.Count(a => a.Status == AppointmentStatus.Completed) / (double)Math.Max(g.Count(), 1)) * 100)
            .DefaultIfEmpty(0)
            .Max();

        var completedAppointments = appointments
            .Where(a => a.Status == AppointmentStatus.Completed && 
                       a.ActualStartTime.HasValue && 
                       a.ActualEndTime.HasValue)
            .ToList();

        var averageProcedureDuration = completedAppointments.Any()
            ? completedAppointments.Average(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalMinutes)
            : 0;

        var onTimeAppointments = appointments.Count(a => 
            a.Status == AppointmentStatus.Completed &&
            a.ActualStartTime.HasValue &&
            Math.Abs((a.ActualStartTime.Value - a.ScheduledDateTime).TotalMinutes) <= 15);
        
        var onTimePercentage = totalSlots > 0 ? (onTimeAppointments / (double)totalSlots) * 100 : 0;

        var result = new
        {
            scheduleUtilization = new
            {
                averageUtilization,
                peakUtilization
            },
            performanceMetrics = new
            {
                averageProcedureDuration = Math.Round(averageProcedureDuration, 1),
                onTimePercentage = Math.Round(onTimePercentage, 1)
            }
        };

        return Ok(result);
    }

    /// <summary>
    /// Расширенная аналитика загруженности специалистов
    /// </summary>
    [HttpGet("staff/workload-detailed")]
    public async Task<IActionResult> GetDetailedStaffWorkloadAnalytics(
        [FromQuery] DateTime? startDate, 
        [FromQuery] DateTime? endDate,
        [FromQuery] Guid? staffId)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var cacheKey = $"reports-analytics:staff-workload-detailed:{staffId?.ToString() ?? "all"}:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }

            var staffQuery = _context.Staff
                .Where(s => !s.IsDeleted && s.IsActive)
                .AsQueryable();

            if (staffId.HasValue)
            {
                staffQuery = staffQuery.Where(s => s.Id == staffId.Value);
            }

            var staffList = await staffQuery
                .Include(s => s.Appointments.Where(a => !a.IsDeleted && 
                                                       a.ScheduledDateTime >= start && 
                                                       a.ScheduledDateTime <= end))
                    .ThenInclude(a => a.Service)
                .ToListAsync();

            var detailedAnalytics = staffList.Select(s =>
            {
                var appointments = s.Appointments.ToList();
                var totalAppointments = appointments.Count(a => a.Status != AppointmentStatus.Cancelled);
                var completedAppointments = appointments.Count(a => a.Status == AppointmentStatus.Completed);
                var cancelledAppointments = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
                var noShowAppointments = appointments.Count(a => a.Status == AppointmentStatus.NoShow);
                var inProgressAppointments = appointments.Count(a => a.Status == AppointmentStatus.InProgress);

                var completedWithTime = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed && 
                               a.ActualStartTime.HasValue && 
                               a.ActualEndTime.HasValue)
                    .ToList();

                var totalWorkHours = completedWithTime.Sum(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalHours);
                var totalScheduledHours = appointments
                    .Where(a => a.Status != AppointmentStatus.Cancelled)
                    .Sum(a => (double)a.DurationMinutes / 60);

                var averageAppointmentDuration = completedWithTime.Any()
                    ? completedWithTime.Average(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalMinutes)
                    : 0;

                var onTimeAppointments = completedWithTime.Count(a => 
                    Math.Abs((a.ActualStartTime!.Value - a.ScheduledDateTime).TotalMinutes) <= 15);

                // Загруженность по дням недели
                var workloadByDayOfWeek = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.ScheduledDateTime.DayOfWeek)
                    .Select(g => new
                    {
                        DayOfWeek = g.Key.ToString(),
                        DayOfWeekNumber = (int)g.Key,
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60)
                    })
                    .OrderBy(x => x.DayOfWeekNumber)
                    .ToList();

                // Загруженность по часам
                var workloadByHour = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.ScheduledDateTime.Hour)
                    .Select(g => new
                    {
                        Hour = g.Key,
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60)
                    })
                    .OrderBy(x => x.Hour)
                    .ToList();

                // Загруженность по дням
                var workloadByDay = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => DateTimeHelper.GetDateUtc(a.ScheduledDateTime))
                    .Select(g => new
                    {
                        Date = g.Key.ToString("yyyy-MM-dd"),
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60),
                        CompletionRate = g.Count() > 0 
                            ? (double)g.Count(a => a.Status == AppointmentStatus.Completed) / g.Count() * 100 
                            : 0
                    })
                    .OrderBy(x => x.Date)
                    .ToList();

                // Загруженность по типам услуг
                var workloadByService = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.ServiceId)
                    .Select(g => new
                    {
                        ServiceId = g.Key,
                        ServiceName = g.First().Service?.Name ?? "Не указано",
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60),
                        AverageDuration = g.Average(a => (double)a.DurationMinutes)
                    })
                    .OrderByDescending(x => x.AppointmentCount)
                    .ToList();

                // Пиковые нагрузки
                var peakLoadDays = workloadByDay
                    .OrderByDescending(x => x.AppointmentCount)
                    .Take(5)
                    .ToList();

                var utilizationRate = totalScheduledHours > 0 
                    ? (totalWorkHours / totalScheduledHours) * 100 
                    : 0;

                var completionRate = totalAppointments > 0 
                    ? (double)completedAppointments / totalAppointments * 100 
                    : 0;

                var noShowRate = totalAppointments > 0 
                    ? (double)noShowAppointments / totalAppointments * 100 
                    : 0;

                return new
                {
                    StaffId = s.Id,
                    StaffName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                    Position = s.Position,
                    Summary = new
                    {
                        TotalAppointments = totalAppointments,
                        CompletedAppointments = completedAppointments,
                        CancelledAppointments = cancelledAppointments,
                        NoShowAppointments = noShowAppointments,
                        InProgressAppointments = inProgressAppointments,
                        TotalWorkHours = Math.Round(totalWorkHours, 2),
                        TotalScheduledHours = Math.Round(totalScheduledHours, 2),
                        UtilizationRate = Math.Round(utilizationRate, 2),
                        CompletionRate = Math.Round(completionRate, 2),
                        NoShowRate = Math.Round(noShowRate, 2),
                        AverageAppointmentDuration = Math.Round(averageAppointmentDuration, 1),
                        OnTimePercentage = completedWithTime.Any() 
                            ? Math.Round((double)onTimeAppointments / completedWithTime.Count * 100, 2) 
                            : 0
                    },
                    WorkloadByDayOfWeek = workloadByDayOfWeek,
                    WorkloadByHour = workloadByHour,
                    WorkloadByDay = workloadByDay,
                    WorkloadByService = workloadByService,
                    PeakLoadDays = peakLoadDays
                };
            }).ToList();

            var result = new
            {
                Period = new { Start = start, End = end },
                StaffAnalytics = detailedAnalytics,
                OverallStatistics = new
                {
                    TotalStaff = staffList.Count,
                    AverageUtilizationRate = detailedAnalytics.Any() 
                        ? detailedAnalytics.Average(s => s.Summary.UtilizationRate) 
                        : 0,
                    AverageCompletionRate = detailedAnalytics.Any() 
                        ? detailedAnalytics.Average(s => s.Summary.CompletionRate) 
                        : 0,
                    TotalAppointments = detailedAnalytics.Sum(s => s.Summary.TotalAppointments),
                    TotalWorkHours = detailedAnalytics.Sum(s => s.Summary.TotalWorkHours)
                }
            };

            var ttlMinutes = _configuration.GetValue<int>("Cache:AnalyticsTTLMinutes", 30);
            await _cache.SetWithTagsAsync(
                cacheKey,
                result,
                new[] { "reports-analytics", "staff-workload" },
                TimeSpan.FromMinutes(ttlMinutes));

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении детальной аналитики загруженности специалистов", error = ex.Message });
        }
    }

    /// <summary>
    /// Сравнительная аналитика загруженности специалистов
    /// </summary>
    [HttpGet("staff/workload-comparison")]
    public async Task<IActionResult> GetStaffWorkloadComparison(
        [FromQuery] DateTime? startDate, 
        [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var staffWorkload = await _context.Staff
                .Where(s => !s.IsDeleted && s.IsActive)
                .Include(s => s.Appointments.Where(a => !a.IsDeleted && 
                                                       a.ScheduledDateTime >= start && 
                                                       a.ScheduledDateTime <= end &&
                                                       a.Status != AppointmentStatus.Cancelled))
                .Select(s => new
                {
                    StaffId = s.Id,
                    StaffName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                    s.Position,
                    Appointments = s.Appointments.ToList()
                })
                .ToListAsync();

            var comparison = staffWorkload
                .Where(s => s.Appointments.Any())
                .Select(s =>
                {
                    var appointments = s.Appointments;
                    var completed = appointments.Count(a => a.Status == AppointmentStatus.Completed);
                    var totalHours = appointments
                        .Where(a => a.Status == AppointmentStatus.Completed && 
                                   a.ActualStartTime.HasValue && 
                                   a.ActualEndTime.HasValue)
                        .Sum(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalHours);
                    
                    return new
                    {
                        s.StaffId,
                        s.StaffName,
                        s.Position,
                        TotalAppointments = appointments.Count,
                        CompletedAppointments = completed,
                        TotalHours = Math.Round(totalHours, 2),
                        CompletionRate = appointments.Count > 0 
                            ? Math.Round((double)completed / appointments.Count * 100, 2) 
                            : 0,
                        AverageAppointmentsPerDay = appointments.Count > 0 
                            ? Math.Round((double)appointments.Count / Math.Max((end - start).TotalDays, 1), 2) 
                            : 0
                    };
                })
                .OrderByDescending(s => s.TotalAppointments)
                .ToList();

            return Ok(new
            {
                Period = new { Start = start, End = end },
                Comparison = comparison,
                Rankings = new
                {
                    MostBusy = comparison.OrderByDescending(c => c.TotalAppointments).Take(5).ToList(),
                    MostEfficient = comparison.OrderByDescending(c => c.CompletionRate).Take(5).ToList(),
                    MostReliable = comparison.OrderByDescending(c => c.AverageAppointmentsPerDay).Take(5).ToList()
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении сравнительной аналитики", error = ex.Message });
        }
    }

    #endregion

    #region Отчеты по загруженности пациентов

    /// <summary>
    /// Расширенная аналитика загруженности пациентов
    /// </summary>
    [HttpGet("patients/workload-detailed")]
    public async Task<IActionResult> GetDetailedPatientWorkloadAnalytics(
        [FromQuery] DateTime? startDate, 
        [FromQuery] DateTime? endDate,
        [FromQuery] Guid? patientId)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var cacheKey = $"reports-analytics:patient-workload-detailed:{patientId?.ToString() ?? "all"}:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }

            var patientsQuery = _context.Patients
                .Where(p => !p.IsDeleted)
                .AsQueryable();

            if (patientId.HasValue)
            {
                patientsQuery = patientsQuery.Where(p => p.Id == patientId.Value);
            }

            var patientsList = await patientsQuery
                .Include(p => p.Appointments.Where(a => !a.IsDeleted && 
                                                      a.ScheduledDateTime >= start && 
                                                      a.ScheduledDateTime <= end))
                    .ThenInclude(a => a.Service)
                .Include(p => p.RehabilitationCourses.Where(c => !c.IsDeleted))
                .ToListAsync();

            var detailedAnalytics = patientsList.Select(p =>
            {
                var appointments = p.Appointments.ToList();
                var totalAppointments = appointments.Count(a => a.Status != AppointmentStatus.Cancelled);
                var completedAppointments = appointments.Count(a => a.Status == AppointmentStatus.Completed);
                var cancelledAppointments = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
                var noShowAppointments = appointments.Count(a => a.Status == AppointmentStatus.NoShow);
                var inProgressAppointments = appointments.Count(a => a.Status == AppointmentStatus.InProgress);

                var activeCourses = p.RehabilitationCourses.Count(c => c.Status == CourseStatus.Active);
                var completedCourses = p.RehabilitationCourses.Count(c => c.Status == CourseStatus.Completed);

                // Активность по дням недели
                var activityByDayOfWeek = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.ScheduledDateTime.DayOfWeek)
                    .Select(g => new
                    {
                        DayOfWeek = g.Key.ToString(),
                        DayOfWeekNumber = (int)g.Key,
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60)
                    })
                    .OrderBy(x => x.DayOfWeekNumber)
                    .ToList();

                // Активность по часам
                var activityByHour = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.ScheduledDateTime.Hour)
                    .Select(g => new
                    {
                        Hour = g.Key,
                        AppointmentCount = g.Count()
                    })
                    .OrderBy(x => x.Hour)
                    .ToList();

                // Активность по дням
                var activityByDay = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => DateTimeHelper.GetDateUtc(a.ScheduledDateTime))
                    .Select(g => new
                    {
                        Date = g.Key.ToString("yyyy-MM-dd"),
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60)
                    })
                    .OrderBy(x => x.Date)
                    .ToList();

                // Активность по типам услуг
                var activityByService = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.ServiceId)
                    .Select(g => new
                    {
                        ServiceId = g.Key,
                        ServiceName = g.First().Service?.Name ?? "Не указано",
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60),
                        AverageDuration = g.Average(a => (double)a.DurationMinutes)
                    })
                    .OrderByDescending(x => x.AppointmentCount)
                    .ToList();

                // Активность по формам обслуживания
                var activityByFormType = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .GroupBy(a => a.FormType)
                    .Select(g => new
                    {
                        FormType = g.Key.ToString(),
                        FormTypeNumber = (int)g.Key,
                        AppointmentCount = g.Count(),
                        TotalHours = g.Sum(a => (double)a.DurationMinutes / 60)
                    })
                    .OrderBy(x => x.FormTypeNumber)
                    .ToList();

                // Частота посещений
                var visitFrequency = totalAppointments > 0 
                    ? Math.Round((double)totalAppointments / Math.Max((end - start).TotalDays, 1), 2) 
                    : 0;

                var completionRate = totalAppointments > 0 
                    ? (double)completedAppointments / totalAppointments * 100 
                    : 0;

                var noShowRate = totalAppointments > 0 
                    ? (double)noShowAppointments / totalAppointments * 100 
                    : 0;

                var attendanceRate = totalAppointments > 0 
                    ? (double)(completedAppointments + inProgressAppointments) / totalAppointments * 100 
                    : 0;

                return new
                {
                    PatientId = p.Id,
                    PatientName = $"{p.LastName} {p.FirstName} {p.MiddleName ?? ""}".Trim(),
                    Summary = new
                    {
                        TotalAppointments = totalAppointments,
                        CompletedAppointments = completedAppointments,
                        CancelledAppointments = cancelledAppointments,
                        NoShowAppointments = noShowAppointments,
                        InProgressAppointments = inProgressAppointments,
                        ActiveCourses = activeCourses,
                        CompletedCourses = completedCourses,
                        VisitFrequency = visitFrequency,
                        CompletionRate = Math.Round(completionRate, 2),
                        NoShowRate = Math.Round(noShowRate, 2),
                        AttendanceRate = Math.Round(attendanceRate, 2)
                    },
                    ActivityByDayOfWeek = activityByDayOfWeek,
                    ActivityByHour = activityByHour,
                    ActivityByDay = activityByDay,
                    ActivityByService = activityByService,
                    ActivityByFormType = activityByFormType
                };
            }).ToList();

            var result = new
            {
                Period = new { Start = start, End = end },
                PatientAnalytics = detailedAnalytics,
                OverallStatistics = new
                {
                    TotalPatients = patientsList.Count,
                    AverageVisitFrequency = detailedAnalytics.Any() 
                        ? detailedAnalytics.Average(p => p.Summary.VisitFrequency) 
                        : 0,
                    AverageCompletionRate = detailedAnalytics.Any() 
                        ? detailedAnalytics.Average(p => p.Summary.CompletionRate) 
                        : 0,
                    AverageNoShowRate = detailedAnalytics.Any() 
                        ? detailedAnalytics.Average(p => p.Summary.NoShowRate) 
                        : 0,
                    TotalAppointments = detailedAnalytics.Sum(p => p.Summary.TotalAppointments)
                }
            };

            var ttlMinutes = _configuration.GetValue<int>("Cache:AnalyticsTTLMinutes", 30);
            await _cache.SetWithTagsAsync(
                cacheKey,
                result,
                new[] { "reports-analytics", "patient-workload" },
                TimeSpan.FromMinutes(ttlMinutes));

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении детальной аналитики загруженности пациентов", error = ex.Message });
        }
    }

    /// <summary>
    /// Сравнительная аналитика активности пациентов
    /// </summary>
    [HttpGet("patients/activity-comparison")]
    public async Task<IActionResult> GetPatientActivityComparison(
        [FromQuery] DateTime? startDate, 
        [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var patientsActivity = await _context.Patients
                .Where(p => !p.IsDeleted)
                .Include(p => p.Appointments.Where(a => !a.IsDeleted && 
                                                       a.ScheduledDateTime >= start && 
                                                       a.ScheduledDateTime <= end &&
                                                       a.Status != AppointmentStatus.Cancelled))
                .Select(p => new
                {
                    PatientId = p.Id,
                    PatientName = $"{p.LastName} {p.FirstName} {p.MiddleName ?? ""}".Trim(),
                    Appointments = p.Appointments.ToList()
                })
                .ToListAsync();

            var comparison = patientsActivity
                .Where(p => p.Appointments.Any())
                .Select(p =>
                {
                    var appointments = p.Appointments;
                    var completed = appointments.Count(a => a.Status == AppointmentStatus.Completed);
                    var noShow = appointments.Count(a => a.Status == AppointmentStatus.NoShow);
                    
                    return new
                    {
                        p.PatientId,
                        p.PatientName,
                        TotalAppointments = appointments.Count,
                        CompletedAppointments = completed,
                        NoShowAppointments = noShow,
                        CompletionRate = appointments.Count > 0 
                            ? Math.Round((double)completed / appointments.Count * 100, 2) 
                            : 0,
                        NoShowRate = appointments.Count > 0 
                            ? Math.Round((double)noShow / appointments.Count * 100, 2) 
                            : 0,
                        AverageAppointmentsPerWeek = appointments.Count > 0 
                            ? Math.Round((double)appointments.Count / Math.Max((end - start).TotalDays / 7, 1), 2) 
                            : 0
                    };
                })
                .OrderByDescending(p => p.TotalAppointments)
                .ToList();

            return Ok(new
            {
                Period = new { Start = start, End = end },
                Comparison = comparison,
                Rankings = new
                {
                    MostActive = comparison.OrderByDescending(c => c.TotalAppointments).Take(10).ToList(),
                    MostReliable = comparison.OrderByDescending(c => c.CompletionRate).Take(10).ToList(),
                    MostFrequent = comparison.OrderByDescending(c => c.AverageAppointmentsPerWeek).Take(10).ToList(),
                    HighNoShowRisk = comparison.OrderByDescending(c => c.NoShowRate).Take(10).ToList()
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении сравнительной аналитики активности пациентов", error = ex.Message });
        }
    }

    #endregion

    #region Отчеты по программам реабилитации

    /// <summary>
    /// Эффективность программ реабилитации
    /// </summary>
    [HttpGet("programs/effectiveness")]
    public async Task<IActionResult> GetProgramEffectiveness([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var programs = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted && 
                       c.StartDate >= start && 
                       c.StartDate <= end)
            .Include(c => c.Patient)
                .ThenInclude(p => p.ProgressMetrics.Where(m => !m.IsDeleted))
            .Include(c => c.RehabProgram)
            .ToListAsync();

        var result = programs.GroupBy(c => c.RehabProgramId)
            .Select(g => new
            {
                programId = g.Key,
                programName = g.First().RehabProgram?.Name ?? "Не указано",
                totalCourses = g.Count(),
                completedCourses = g.Count(c => c.Status == CourseStatus.Completed),
                activeCourses = g.Count(c => c.Status == CourseStatus.Active),
                patientsWithMetrics = g.Count(c => c.Patient.ProgressMetrics.Any(m => m.IsBaseline && m.IsEndline)),
                averageImprovement = g
                    .Where(c => c.Patient.ProgressMetrics.Any(m => m.IsBaseline && m.IsEndline))
                    .SelectMany(c => c.Patient.ProgressMetrics)
                    .Where(m => m.IsBaseline || m.IsEndline)
                    .GroupBy(m => m.PatientId)
                    .Select(patientMetrics =>
                    {
                        var baseline = patientMetrics.FirstOrDefault(m => m.IsBaseline);
                        var endline = patientMetrics.FirstOrDefault(m => m.IsEndline);
                        
                        if (baseline != null && endline != null)
                        {
                            var improvement = 0.0;
                            if (baseline.VASScore.HasValue && endline.VASScore.HasValue)
                                improvement += (baseline.VASScore.Value - endline.VASScore.Value) / baseline.VASScore.Value * 100;
                            if (baseline.BarthelIndex.HasValue && endline.BarthelIndex.HasValue)
                                improvement += (endline.BarthelIndex.Value - baseline.BarthelIndex.Value) / 100.0 * 100;
                            return improvement;
                        }
                        return 0.0;
                    })
                    .Where(i => i > 0)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderByDescending(r => r.averageImprovement)
            .ToList();

        return Ok(result);
    }

    /// <summary>
    /// Прогнозы длительности курсов
    /// </summary>
    [HttpGet("programs/predictions")]
    public async Task<IActionResult> GetCoursePredictions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-12);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var completedCourses = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted && 
                       c.StartDate >= start && 
                       c.StartDate <= end &&
                       c.Status == CourseStatus.Completed &&
                       c.EndDate.HasValue)
            .Include(c => c.Patient)
            .Include(c => c.RehabProgram)
            .ToListAsync();

        var predictions = completedCourses.Select(c => new
        {
            CourseId = c.Id,
            ProgramName = c.RehabProgram?.Name ?? "Не указано",
            PatientName = $"{c.Patient.LastName} {c.Patient.FirstName}".Trim(),
            ActualDuration = (c.EndDate!.Value - c.StartDate).TotalDays,
            PlannedDuration = c.PlannedEndDate.HasValue ? (c.PlannedEndDate.Value - c.StartDate).TotalDays : 0,
            PredictedDuration = CalculatePredictedDuration(c),
            RiskScore = CalculateRiskScore(c),
            CompletionProbability = CalculateCompletionProbability(c)
        }).ToList();

        return Ok(predictions);
    }

    #endregion

    #region Финансовая аналитика

    /// <summary>
    /// Финансовая аналитика
    /// </summary>
    [HttpGet("financial")]
    public async Task<IActionResult> GetFinancialAnalytics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var invoices = await _context.Invoices
                .Where(i => !i.IsDeleted && i.IssueDate >= start && i.IssueDate <= end)
                .ToListAsync();

            var totalRevenue = invoices.Where(i => i.Status == InvoiceStatus.Paid || 
                                                   i.Status == InvoiceStatus.Issued ||
                                                   i.Status == InvoiceStatus.PartiallyPaid)
                .Sum(i => i.TotalAmount);

            var activeStaffCount = await _context.Staff
                .Where(s => !s.IsDeleted && s.IsActive)
                .CountAsync();
            var staffExpenses = activeStaffCount * 50000m;

            var payments = await _context.Payments
                .Where(p => !p.IsDeleted && p.PaymentDate >= start && p.PaymentDate <= end)
                .ToListAsync();

            var operationalExpenses = payments.Where(p => p.Status == PaymentStatus.Completed)
                .Sum(p => p.Amount) * 0.3m;

            var totalExpenses = staffExpenses + operationalExpenses;
            var netProfit = totalRevenue - totalExpenses;
            
            if (invoices.Count == 0)
            {
                return Ok(new
                {
                    TotalRevenue = 0m,
                    TotalExpenses = staffExpenses,
                    NetProfit = -staffExpenses,
                    RevenueByService = new List<object>(),
                    RevenueByMonth = new List<object>(),
                    OutstandingInvoices = 0,
                    AverageInvoiceAmount = 0m,
                    CollectionRate = 0.0
                });
            }

            var revenueByService = await _context.InvoiceItems
                .Where(ii => !ii.IsDeleted && ii.Invoice != null &&
                            ii.Invoice.IssueDate >= start && ii.Invoice.IssueDate <= end)
                .Include(ii => ii.Service)
                .Include(ii => ii.Invoice)
                .GroupBy(ii => new { ii.ServiceId, ServiceName = ii.Service != null ? ii.Service.Name : "Не указано" })
                .Select(g => new
                {
                    ServiceName = g.Key.ServiceName,
                    Revenue = g.Sum(ii => ii.LineTotal),
                    Count = g.Count()
                })
                .ToListAsync();

            var revenueByMonth = invoices
                .GroupBy(i => new { Year = i.IssueDate.Year, Month = i.IssueDate.Month })
                .Select(g => new
                {
                    Month = $"{g.Key.Year}-{g.Key.Month:D2}",
                    Revenue = g.Sum(i => i.TotalAmount),
                    Expenses = g.Key.Month * 100000m,
                    Profit = g.Sum(i => i.TotalAmount) - (g.Key.Month * 100000m)
                })
                .OrderBy(x => x.Month)
                .ToList();

            var outstandingInvoices = invoices.Count(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid);
            var averageInvoiceAmount = invoices.Count > 0 ? invoices.Average(i => i.TotalAmount) : 0;
            var paidInvoices = invoices.Count(i => i.Status == InvoiceStatus.Paid || i.Status == InvoiceStatus.PartiallyPaid);
            var collectionRate = invoices.Count > 0 ? (double)paidInvoices / invoices.Count * 100 : 0;

            return Ok(new
            {
                TotalRevenue = Math.Round(totalRevenue, 2),
                TotalExpenses = Math.Round(totalExpenses, 2),
                NetProfit = Math.Round(netProfit, 2),
                RevenueByService = revenueByService,
                RevenueByMonth = revenueByMonth,
                OutstandingInvoices = outstandingInvoices,
                AverageInvoiceAmount = Math.Round(averageInvoiceAmount, 2),
                CollectionRate = Math.Round(collectionRate, 2)
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении финансовой аналитики", error = ex.Message });
        }
    }

    #endregion

    #region Аналитика мобильной реабилитации

    /// <summary>
    /// Аналитика мобильной реабилитации
    /// </summary>
    [HttpGet("mobile-rehab")]
    public async Task<IActionResult> GetMobileRehabAnalytics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var visits = await _context.MobileVisits
                .Where(v => !v.IsDeleted && v.ScheduledDateTime >= start && v.ScheduledDateTime <= end)
                .Include(v => v.MobileBrigade)
                .ToListAsync();

            var totalVisits = visits.Count;
            var completedVisits = visits.Count(v => v.Status == MobileVisitStatus.Completed);
            var totalDistanceKm = visits.Where(v => v.DistanceKm.HasValue).Sum(v => (decimal)v.DistanceKm!.Value);
            
            if (totalVisits == 0)
            {
                return Ok(new
                {
                    TotalVisits = 0,
                    CompletedVisits = 0,
                    TotalDistance = 0.0,
                    TotalCost = 0m,
                    AverageDuration = 0.0,
                    EfficiencyByBrigade = new List<object>(),
                    VisitsByDay = new List<object>(),
                    CostBreakdown = new
                    {
                        Fuel = 0m,
                        Personnel = 0m,
                        Equipment = 0m,
                        Total = 0m
                    }
                });
            }

            var fuelCost = totalDistanceKm * 15m;
            var personnelCost = (decimal)(visits.Where(v => v.ActualDurationMinutes.HasValue)
                .Sum(v => v.ActualDurationMinutes!.Value) / 60.0) * 500m;
            var equipmentCost = totalVisits * 200m;
            var totalCost = fuelCost + personnelCost + equipmentCost;

            var averageDuration = visits.Where(v => v.ActualDurationMinutes.HasValue)
                .Any() ? visits.Where(v => v.ActualDurationMinutes.HasValue)
                    .Average(v => v.ActualDurationMinutes!.Value) : 0;

            var efficiencyByBrigade = visits
                .Where(v => v.MobileBrigade != null)
                .GroupBy(v => new { v.MobileBrigadeId, BrigadeName = v.MobileBrigade!.Name })
                .Select(g => new
                {
                    BrigadeName = g.Key.BrigadeName,
                    VisitsCount = g.Count(),
                    CompletionRate = g.Count() > 0 ? (double)g.Count(v => v.Status == MobileVisitStatus.Completed) / g.Count() * 100 : 0,
                    AverageDistance = g.Where(v => v.DistanceKm.HasValue).Any() 
                        ? g.Where(v => v.DistanceKm.HasValue).Average(v => v.DistanceKm!.Value) : 0,
                    CostPerVisit = g.Count() > 0 ? (double)totalCost / g.Count() : 0
                })
                .ToList();

            var visitsByDay = visits
                .GroupBy(v => DateTimeHelper.GetDateUtc(v.ScheduledDateTime))
                .Select(g => new
                {
                    Date = g.Key.ToString("yyyy-MM-dd"),
                    Count = g.Count(),
                    Distance = g.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value)
                })
                .OrderBy(x => x.Date)
                .ToList();

            return Ok(new
            {
                TotalVisits = totalVisits,
                CompletedVisits = completedVisits,
                TotalDistance = Math.Round((double)totalDistanceKm, 2),
                TotalCost = Math.Round(totalCost, 2),
                AverageDuration = Math.Round(averageDuration, 1),
                EfficiencyByBrigade = efficiencyByBrigade,
                VisitsByDay = visitsByDay,
                CostBreakdown = new
                {
                    Fuel = Math.Round(fuelCost, 2),
                    Personnel = Math.Round(personnelCost, 2),
                    Equipment = Math.Round(equipmentCost, 2),
                    Total = Math.Round(totalCost, 2)
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении аналитики мобильной реабилитации", error = ex.Message });
        }
    }

    #endregion

    #region Аналитика оборудования

    /// <summary>
    /// Аналитика по оборудованию
    /// </summary>
    [HttpGet("equipment")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetEquipmentAnalytics()
    {
        try
        {
            // Используем AsNoTracking и проекцию для избежания циклических ссылок
            var equipmentData = await _context.Resources
                .AsNoTracking()
                .Where(r => !r.IsDeleted && r.ResourceType == ResourceType.Equipment)
                .Select(r => new
                {
                    r.Id,
                    ResourceType = r.ResourceType.ToString(),
                    r.IsActive,
                    AvailabilityStatus = r.AvailabilityStatus.ToString()
                })
                .ToListAsync();

            // Если нет оборудования, берем первые 50 ресурсов любого типа
            var allResourcesData = equipmentData.Count == 0
                ? await _context.Resources
                    .AsNoTracking()
                    .Where(r => !r.IsDeleted)
                    .Take(50)
                    .Select(r => new
                    {
                        r.Id,
                        ResourceType = r.ResourceType.ToString(),
                        r.IsActive,
                        AvailabilityStatus = r.AvailabilityStatus.ToString()
                    })
                    .ToListAsync()
                : equipmentData;

            var totalEquipment = allResourcesData?.Count ?? 0;
            var activeEquipment = allResourcesData?.Count(e => e.IsActive) ?? 0;
            var utilizationRate = totalEquipment > 0 ? (double)activeEquipment / totalEquipment * 100 : 0;
            var maintenanceDue = allResourcesData?.Count(e => e.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance.ToString()) ?? 0;

            var equipmentByCategoryList = allResourcesData?
                .GroupBy(e => e.ResourceType ?? "Unknown")
                .Select(g => new
                {
                    Category = g.Key ?? "Unknown",
                    Count = g.Count(),
                    UtilizationRate = g.Count() > 0 ? (double)g.Count(ge => ge.IsActive) / g.Count() * 100 : 0
                })
                .ToList();
            var equipmentByCategory = equipmentByCategoryList != null ? equipmentByCategoryList.Cast<object>().ToList() : new List<object>();

            var equipmentByStatusList = allResourcesData?
                .GroupBy(e => e.IsActive ? "Активно" : "Неактивно")
                .Select(g => new
                {
                    Status = g.Key ?? "Unknown",
                    Count = g.Count()
                })
                .ToList();
            var equipmentByStatus = equipmentByStatusList != null ? equipmentByStatusList.Cast<object>().ToList() : new List<object>();

            return Ok(new
            {
                TotalEquipment = totalEquipment,
                ActiveEquipment = activeEquipment,
                UtilizationRate = Math.Round(utilizationRate, 2),
                MaintenanceDue = maintenanceDue,
                EquipmentByCategory = equipmentByCategory,
                EquipmentByStatus = equipmentByStatus
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting equipment analytics");
            return StatusCode(500, new { message = "Ошибка при получении аналитики оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Статистика по оборудованию
    /// </summary>
    [HttpGet("equipment/statistics")]
    public async Task<IActionResult> GetEquipmentStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        // Используем AsNoTracking и проекцию для избежания циклических ссылок
        var resources = await _context.Resources
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .Select(r => new
            {
                r.Id,
                r.Name,
                AppointmentCount = r.Appointments.Count(a => !a.IsDeleted && 
                    a.ScheduledDateTime >= start && 
                    a.ScheduledDateTime <= end),
                TotalHours = r.Appointments
                    .Where(a => !a.IsDeleted && 
                        a.ScheduledDateTime >= start && 
                        a.ScheduledDateTime <= end &&
                        a.ActualStartTime.HasValue && 
                        a.ActualEndTime.HasValue)
                    .Sum(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalHours)
            })
            .ToListAsync();

        var totalAppointments = resources.Sum(r => r.AppointmentCount);

        var equipmentUsage = resources.Select(r => new
        {
            resourceId = r.Id,
            resourceName = r.Name,
            usageCount = r.AppointmentCount,
            totalHours = r.TotalHours,
            usagePercentage = totalAppointments > 0 ? (r.AppointmentCount / (double)totalAppointments) * 100 : 0
        }).ToList();

        var result = new
        {
            equipmentUsage
        };

        return Ok(result);
    }

    #endregion

    #region Отчеты по расписанию

    /// <summary>
    /// Статистика по расписанию
    /// </summary>
    [HttpGet("schedule/statistics")]
    public async Task<IActionResult> GetScheduleStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var appointments = await _context.Appointments
            .Where(a => !a.IsDeleted && 
                       a.ScheduledDateTime >= start && 
                       a.ScheduledDateTime <= end)
            .ToListAsync();

        var totalAppointments = appointments.Count;
        var completedAppointments = appointments.Count(a => a.Status == AppointmentStatus.Completed);
        var cancelledAppointments = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
        var noShowAppointments = appointments.Count(a => a.Status == AppointmentStatus.NoShow);

        var result = new
        {
            totalAppointments,
            completedAppointments,
            cancelledAppointments,
            noShowAppointments,
            completionRate = totalAppointments > 0 ? (double)completedAppointments / totalAppointments * 100 : 0,
            cancellationRate = totalAppointments > 0 ? (double)cancelledAppointments / totalAppointments * 100 : 0,
            noShowRate = totalAppointments > 0 ? (double)noShowAppointments / totalAppointments * 100 : 0
        };

        return Ok(result);
    }

    #endregion

    #region Отчеты по социальному мониторингу

    /// <summary>
    /// Статистика по социальному мониторингу
    /// </summary>
    [HttpGet("social-monitoring")]
    public async Task<IActionResult> GetSocialMonitoringStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-3);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var cacheKey = $"reports-analytics:social-monitoring:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }

            var totalCalls = await _context.CallRecords
                .AsNoTracking()
                .Where(cr => !cr.IsDeleted && cr.CallDateTime >= start && cr.CallDateTime <= end)
                .CountAsync();

            var callsByStatus = await _context.CallRecords
                .AsNoTracking()
                .Where(cr => !cr.IsDeleted && cr.CallDateTime >= start && cr.CallDateTime <= end)
                .GroupBy(cr => cr.Status)
                .Select(g => new
                {
                    Status = g.Key.ToString(),
                    Count = g.Count()
                })
                .ToListAsync();

            var totalAppointments = await _context.CommitteeAppointments
                .AsNoTracking()
                .Where(ca => !ca.IsDeleted && ca.ScheduledDateTime >= start && ca.ScheduledDateTime <= end)
                .CountAsync();

            var result = new
            {
                Period = new
                {
                    Start = start,
                    End = end
                },
                TotalCalls = totalCalls,
                CallsByStatus = callsByStatus,
                TotalAppointments = totalAppointments
            };

            var ttlHours = _configuration.GetValue<int>("Cache:ReportsTTLHours", 1);
            await _cache.SetWithTagsAsync(
                cacheKey,
                result,
                new[] { "reports-analytics", "social-monitoring" },
                TimeSpan.FromHours(ttlHours));

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении статистики социального мониторинга", error = ex.Message });
        }
    }

    #endregion

    #region Тренды

    /// <summary>
    /// Тренды показателей
    /// </summary>
    [HttpGet("trends")]
    public async Task<IActionResult> GetTrends([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, [FromQuery] string metric = "all")
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var trends = new List<object>();
        
        if (metric == "all" || metric == "patients")
        {
            var patientTrends = await _context.Patients
                .Where(p => !p.IsDeleted && p.CreatedAt >= start && p.CreatedAt <= end)
                .GroupBy(p => new { Year = p.CreatedAt.Year, Month = p.CreatedAt.Month })
                .Select(g => new
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Patients = g.Count(),
                    Metric = "patients"
                })
                .ToListAsync();
            trends.AddRange(patientTrends);
        }

        if (metric == "all" || metric == "appointments")
        {
            var appointmentTrends = await _context.Appointments
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= start && 
                           a.ScheduledDateTime <= end &&
                           a.Status != AppointmentStatus.Cancelled)
                .GroupBy(a => new { Year = a.ScheduledDateTime.Year, Month = a.ScheduledDateTime.Month })
                .Select(g => new
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Appointments = g.Count(),
                    Completed = g.Count(a => a.Status == AppointmentStatus.Completed),
                    Metric = "appointments"
                })
                .ToListAsync();
            trends.AddRange(appointmentTrends);
        }

        if (metric == "all" || metric == "courses")
        {
            var courseTrends = await _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.StartDate >= start && c.StartDate <= end)
                .GroupBy(c => new { Year = c.StartDate.Year, Month = c.StartDate.Month })
                .Select(g => new
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Courses = g.Count(),
                    Completed = g.Count(c => c.Status == CourseStatus.Completed),
                    Metric = "courses"
                })
                .ToListAsync();
            trends.AddRange(courseTrends);
        }

        return Ok(trends.OrderBy(t => ((dynamic)t).Date));
    }

    #endregion

    #region Сравнительная аналитика

    /// <summary>
    /// Сравнительная аналитика (текущий период vs предыдущий)
    /// </summary>
    [HttpGet("comparison")]
    public async Task<IActionResult> GetComparisonAnalytics(
        [FromQuery] DateTime? currentStart,
        [FromQuery] DateTime? currentEnd,
        [FromQuery] DateTime? previousStart,
        [FromQuery] DateTime? previousEnd)
    {
        try
        {
            var now = DateTime.UtcNow;
            var currentStartDefault = now.AddMonths(-1);
            var currentEndDefault = now;
            var previousStartDefault = currentStartDefault.AddMonths(-1);
            var previousEndDefault = currentStartDefault.AddDays(-1);

            var currentStartUtc = currentStart.HasValue ? DateTimeHelper.ToUtc(currentStart.Value) : currentStartDefault;
            var currentEndUtc = currentEnd.HasValue ? DateTimeHelper.ToUtc(currentEnd.Value) : currentEndDefault;
            var previousStartUtc = previousStart.HasValue ? DateTimeHelper.ToUtc(previousStart.Value) : previousStartDefault;
            var previousEndUtc = previousEnd.HasValue ? DateTimeHelper.ToUtc(previousEnd.Value) : previousEndDefault;

            var currentPatients = await _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.StartDate >= currentStartUtc && c.StartDate <= currentEndUtc)
                .Select(c => c.PatientId)
                .Distinct()
                .CountAsync();

            var currentAppointments = await _context.Appointments
                .Where(a => !a.IsDeleted && a.ScheduledDateTime >= currentStartUtc && a.ScheduledDateTime <= currentEndUtc)
                .CountAsync();

            var currentCourses = await _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.StartDate >= currentStartUtc && c.StartDate <= currentEndUtc)
                .CountAsync();

            var currentRevenue = await _context.Invoices
                .Where(i => !i.IsDeleted && i.IssueDate >= currentStartUtc && i.IssueDate <= currentEndUtc)
                .SumAsync(i => i.TotalAmount);

            var previousPatients = await _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.StartDate >= previousStartUtc && c.StartDate <= previousEndUtc)
                .Select(c => c.PatientId)
                .Distinct()
                .CountAsync();

            var previousAppointments = await _context.Appointments
                .Where(a => !a.IsDeleted && a.ScheduledDateTime >= previousStartUtc && a.ScheduledDateTime <= previousEndUtc)
                .CountAsync();

            var previousCourses = await _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.StartDate >= previousStartUtc && c.StartDate <= previousEndUtc)
                .CountAsync();

            var previousRevenue = await _context.Invoices
                .Where(i => !i.IsDeleted && i.IssueDate >= previousStartUtc && i.IssueDate <= previousEndUtc)
                .SumAsync(i => i.TotalAmount);

            var patientsChange = currentPatients - previousPatients;
            var patientsPercentage = previousPatients > 0 ? (double)patientsChange / previousPatients * 100 : 0;

            var appointmentsChange = currentAppointments - previousAppointments;
            var appointmentsPercentage = previousAppointments > 0 ? (double)appointmentsChange / previousAppointments * 100 : 0;

            var coursesChange = currentCourses - previousCourses;
            var coursesPercentage = previousCourses > 0 ? (double)coursesChange / previousCourses * 100 : 0;

            var revenueChange = (double)(currentRevenue - previousRevenue);
            var revenuePercentage = previousRevenue > 0 ? revenueChange / (double)previousRevenue * 100 : 0;

            return Ok(new
            {
                CurrentPeriod = new
                {
                    Patients = currentPatients,
                    Appointments = currentAppointments,
                    Courses = currentCourses,
                    Revenue = Math.Round(currentRevenue, 2)
                },
                PreviousPeriod = new
                {
                    Patients = previousPatients,
                    Appointments = previousAppointments,
                    Courses = previousCourses,
                    Revenue = Math.Round(previousRevenue, 2)
                },
                Changes = new
                {
                    Patients = new { Value = patientsChange, Percentage = Math.Round(patientsPercentage, 2) },
                    Appointments = new { Value = appointmentsChange, Percentage = Math.Round(appointmentsPercentage, 2) },
                    Courses = new { Value = coursesChange, Percentage = Math.Round(coursesPercentage, 2) },
                    Revenue = new { Value = Math.Round(revenueChange, 2), Percentage = Math.Round(revenuePercentage, 2) }
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении сравнительной аналитики", error = ex.Message });
        }
    }

    #endregion

    #region Экспорт отчетов

    /// <summary>
    /// Экспорт отчета
    /// </summary>
    [HttpGet("export/{reportType}")]
    public async Task<IActionResult> ExportReport(
        string reportType,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string format = "excel")
    {
        try
        {
            object reportData = reportType.ToLower() switch
            {
                "overview" => await GetOverviewReportData(startDate, endDate),
                "inpatient" => await GetInpatientReportData(startDate, endDate),
                "mobile-rehab" => await GetMobileRehabReportData(startDate, endDate),
                "patients" => await GetPatientsReportData(startDate, endDate),
                "staff" => await GetStaffReportData(startDate, endDate),
                "equipment" => await GetEquipmentReportData(startDate, endDate),
                "financial" => await GetFinancialReportData(startDate, endDate),
                "operational" => await GetOperationalReportData(startDate, endDate),
                "clinical" => await GetClinicalReportData(startDate, endDate),
                "quality" => await GetOperationalReportData(startDate, endDate), // Используем operational для качества
                "bed-occupancy" => await GetBedOccupancyTrendData(startDate, endDate),
                "waitlist-conversion" => await GetWaitlistConversionData(startDate, endDate),
                "no-show-rate" => await GetNoShowRateData(startDate, endDate),
                "icf-progress" => await GetICFProgressData(startDate, endDate),
                "goal-achievement" => await GetGoalAchievementData(startDate, endDate),
                "length-of-stay" => await GetLengthOfStayData(startDate, endDate),
                "burnout-indicator" => await GetBurnoutIndicatorData(startDate, endDate),
                "productivity" => await GetProductivityData(startDate, endDate),
                _ => throw new ArgumentException($"Неизвестный тип отчета: {reportType}")
            };

            byte[] fileBytes;
            string contentType;
            string fileName;

            var start = startDate?.ToString("yyyyMMdd") ?? "all";
            var end = endDate?.ToString("yyyyMMdd") ?? "all";

            if (format.ToLower() == "pdf")
            {
                fileBytes = await _exportService.ExportToPdfAsync(reportType, reportData, startDate, endDate);
                contentType = "application/pdf";
                fileName = $"report-{reportType}-{start}-{end}.pdf";
            }
            else
            {
                fileBytes = await _exportService.ExportToExcelAsync(reportType, reportData, startDate, endDate);
                contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                fileName = $"report-{reportType}-{start}-{end}.xlsx";
            }

            return File(fileBytes, contentType, fileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка при экспорте отчета: {ex.Message}" });
        }
    }

    private async Task<object> GetInpatientReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetBedStatistics(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return okResult.Value ?? new { };
        }
        return new { };
    }

    private async Task<object> GetMobileRehabReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetMobileRehabAnalytics(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return okResult.Value ?? new { };
        }
        return new { };
    }

    private async Task<object> GetPatientsReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetPatientsStatistics(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return okResult.Value ?? new { };
        }
        return new { };
    }

    private async Task<object> GetStaffReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetStaffWorkload(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return new { workload = okResult.Value };
        }
        return new { };
    }

    private async Task<object> GetEquipmentReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetEquipmentStatistics(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return okResult.Value ?? new { };
        }
        return new { };
    }

    private async Task<object> GetFinancialReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetFinancialAnalytics(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return okResult.Value ?? new { };
        }
        return new { };
    }

    private async Task<object> GetOverviewReportData(DateTime? startDate, DateTime? endDate)
    {
        var response = await GetOverview(startDate, endDate);
        if (response is OkObjectResult okResult)
        {
            return okResult.Value ?? new { };
        }
        return new { };
    }

    #endregion

    #region Вспомогательные методы

    private static double CalculatePredictedDuration(RehabilitationCourse course)
    {
        var baseDuration = 30.0;
        
        if (course.RehabProgram != null)
        {
            baseDuration += 5;
        }

        if (course.Patient != null)
        {
            var age = DateTime.UtcNow.Year - course.Patient.DateOfBirth.Year;
            if (age > 70) baseDuration += 10;
            else if (age > 60) baseDuration += 5;
        }

        return baseDuration;
    }

    private static double CalculateRiskScore(RehabilitationCourse course)
    {
        var riskScore = 0.0;

        var noShowCount = course.Appointments?.Count(a => !a.IsDeleted && a.Status == AppointmentStatus.NoShow) ?? 0;
        riskScore += noShowCount * 10;

        var daysSinceStart = (DateTime.UtcNow - course.StartDate).TotalDays;
        var plannedDuration = course.PlannedEndDate.HasValue 
            ? (course.PlannedEndDate.Value - course.StartDate).TotalDays 
            : 30;
        if (daysSinceStart > plannedDuration * 0.8)
        {
            riskScore += 20;
        }

        if (course.Patient?.ProgressMetrics == null || 
            !course.Patient.ProgressMetrics.Any(m => !m.IsDeleted && m.IsBaseline))
        {
            riskScore += 15;
        }

        return Math.Min(riskScore, 100);
    }

    private static double CalculateCompletionProbability(RehabilitationCourse course)
    {
        var probability = 100.0;

        var riskScore = CalculateRiskScore(course);
        probability -= riskScore * 0.5;

        var noShowCount = course.Appointments?.Count(a => !a.IsDeleted && a.Status == AppointmentStatus.NoShow) ?? 0;
        probability -= noShowCount * 5;

        return Math.Max(probability, 0);
    }

    private static string GetRiskLevel(double riskScore)
    {
        if (riskScore >= 70) return "Высокий";
        if (riskScore >= 40) return "Средний";
        return "Низкий";
    }

    private static List<string> GetRecommendations(RehabilitationCourse course)
    {
        var recommendations = new List<string>();

        var noShowCount = course.Appointments?.Count(a => !a.IsDeleted && a.Status == AppointmentStatus.NoShow) ?? 0;
        if (noShowCount > 2)
        {
            recommendations.Add("Увеличить контакт с пациентом из-за пропусков");
        }

        if (course.Patient?.ProgressMetrics == null || 
            !course.Patient.ProgressMetrics.Any(m => !m.IsDeleted && m.IsBaseline))
        {
            recommendations.Add("Требуется проведение базовых измерений");
        }

        var daysSinceStart = (DateTime.UtcNow - course.StartDate).TotalDays;
        var plannedDuration = course.PlannedEndDate.HasValue 
            ? (course.PlannedEndDate.Value - course.StartDate).TotalDays 
            : 30;
        if (daysSinceStart > plannedDuration * 0.8)
        {
            recommendations.Add("Курс близок к завершению - проверить прогресс");
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add("Риски в пределах нормы");
        }

        return recommendations;
    }

    #endregion

    #region Advanced Operational Metrics

    /// <summary>
    /// Динамика загрузки коек за последние 30 дней
    /// </summary>
    [HttpGet("operational/bed-occupancy-trend")]
    public async Task<IActionResult> GetBedOccupancyTrend([FromQuery] int? days = 30)
    {
        try
        {
            var endDate = DateTime.UtcNow.Date;
            var startDate = endDate.AddDays(-(days ?? 30));
            
            var totalBeds = await _context.Beds
                .AsNoTracking()
                .CountAsync(b => !b.IsDeleted);
            
            var trendData = new List<object>();
            
            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var occupiedBeds = await _context.BedOccupancies
                    .AsNoTracking()
                    .CountAsync(bo => !bo.IsDeleted && 
                                   bo.AdmissionDate <= date && 
                                   (bo.DischargeDate == null || bo.DischargeDate >= date));
                
                var occupancyRate = totalBeds > 0 ? (double)occupiedBeds / totalBeds * 100 : 0;
                
                trendData.Add(new
                {
                    Date = date.ToString("yyyy-MM-dd"),
                    OccupiedBeds = occupiedBeds,
                    TotalBeds = totalBeds,
                    OccupancyRate = Math.Round(occupancyRate, 2),
                    AvailableBeds = totalBeds - occupiedBeds
                });
            }
            
            return Ok(new
            {
                Period = new { Start = startDate, End = endDate },
                TotalBeds = totalBeds,
                Trend = trendData
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения динамики загрузки коек");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Воронка конверсии: Направление -> Лист ожидания -> Госпитализация
    /// </summary>
    [HttpGet("operational/waitlist-conversion")]
    public async Task<IActionResult> GetWaitlistConversion([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-3);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            // Направления (CallRecords, которые были преобразованы в Patient или имеют статус прохождения комиссии)
            // Используем CallRecords, которые прошли комиссию или были преобразованы в пациента
            var referrals = await _context.CallRecords
                .AsNoTracking()
                .CountAsync(cr => !cr.IsDeleted && 
                                cr.CreatedAt >= start && 
                                cr.CreatedAt <= end &&
                                (cr.Status == CallRecordStatus.MedicalCommissionPassed || cr.PatientId != null));
            
            // Записи в листе ожидания
            var waitlistEntries = await _context.WaitingListEntries
                .AsNoTracking()
                .CountAsync(wle => !wle.IsDeleted && 
                                 wle.AddedDate >= start && 
                                 wle.AddedDate <= end);
            
            // Госпитализации (BedOccupancies)
            var admissions = await _context.BedOccupancies
                .AsNoTracking()
                .CountAsync(bo => !bo.IsDeleted && 
                                bo.AdmissionDate >= start && 
                                bo.AdmissionDate <= end);
            
            // Конверсия из листа ожидания в госпитализацию
            var waitlistToAdmission = await _context.WaitingListEntries
                .AsNoTracking()
                .Where(wle => !wle.IsDeleted && 
                            wle.AddedDate >= start && 
                            wle.AddedDate <= end &&
                            wle.CommitteeAppointmentId != null)
                .CountAsync();
            
            return Ok(new
            {
                Referrals = referrals,
                WaitlistEntries = waitlistEntries,
                Admissions = admissions,
                WaitlistToAdmission = waitlistToAdmission,
                ConversionRates = new
                {
                    ReferralToWaitlist = referrals > 0 ? Math.Round((double)waitlistEntries / referrals * 100, 2) : 0,
                    WaitlistToAdmission = waitlistEntries > 0 ? Math.Round((double)waitlistToAdmission / waitlistEntries * 100, 2) : 0,
                    OverallConversion = referrals > 0 ? Math.Round((double)admissions / referrals * 100, 2) : 0
                },
                Funnel = new[]
                {
                    new { Stage = "Направления", Count = referrals, Percentage = 100.0 },
                    new { Stage = "Лист ожидания", Count = waitlistEntries, Percentage = referrals > 0 ? Math.Round((double)waitlistEntries / referrals * 100, 2) : 0 },
                    new { Stage = "Госпитализация", Count = admissions, Percentage = referrals > 0 ? Math.Round((double)admissions / referrals * 100, 2) : 0 }
                }
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения воронки конверсии");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Процент пропущенных/отмененных назначений (No-Show Rate)
    /// </summary>
    [HttpGet("operational/no-show-rate")]
    public async Task<IActionResult> GetNoShowRate([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, [FromQuery] string? period = "week")
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-3);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= start && 
                           a.ScheduledDateTime <= end)
                .ToListAsync();
            
            var totalAppointments = appointments.Count;
            var cancelled = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
            var noShow = appointments.Count(a => a.Status == AppointmentStatus.NoShow);
            var completed = appointments.Count(a => a.Status == AppointmentStatus.Completed);
            
            // Группировка по периодам
            var groupedData = new List<object>();
            
            if (period == "week")
            {
                var weeklyGroups = appointments
                    .GroupBy(a => System.Globalization.CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(
                        a.ScheduledDateTime, 
                        System.Globalization.CalendarWeekRule.FirstDay, 
                        DayOfWeek.Monday))
                    .OrderBy(g => g.Key);
                
                foreach (var weekGroup in weeklyGroups)
                {
                    var weekAppointments = weekGroup.ToList();
                    var weekCancelled = weekAppointments.Count(a => a.Status == AppointmentStatus.Cancelled);
                    var weekNoShow = weekAppointments.Count(a => a.Status == AppointmentStatus.NoShow);
                    var weekTotal = weekAppointments.Count;
                    var weekNoShowRate = weekTotal > 0 ? Math.Round((double)(weekCancelled + weekNoShow) / weekTotal * 100, 2) : 0;
                    
                    groupedData.Add(new
                    {
                        Period = $"Неделя {weekGroup.Key}",
                        Week = weekGroup.Key,
                        Total = weekTotal,
                        Cancelled = weekCancelled,
                        NoShow = weekNoShow,
                        Completed = weekAppointments.Count(a => a.Status == AppointmentStatus.Completed),
                        NoShowRate = weekNoShowRate
                    });
                }
            }
            else // month
            {
                var monthlyGroups = appointments
                    .GroupBy(a => new { a.ScheduledDateTime.Year, a.ScheduledDateTime.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);
                
                foreach (var monthGroup in monthlyGroups)
                {
                    var monthAppointments = monthGroup.ToList();
                    var monthCancelled = monthAppointments.Count(a => a.Status == AppointmentStatus.Cancelled);
                    var monthNoShow = monthAppointments.Count(a => a.Status == AppointmentStatus.NoShow);
                    var monthTotal = monthAppointments.Count;
                    var monthNoShowRate = monthTotal > 0 ? Math.Round((double)(monthCancelled + monthNoShow) / monthTotal * 100, 2) : 0;
                    
                    groupedData.Add(new
                    {
                        Period = $"{monthGroup.Key.Year}-{monthGroup.Key.Month:D2}",
                        Year = monthGroup.Key.Year,
                        Month = monthGroup.Key.Month,
                        Total = monthTotal,
                        Cancelled = monthCancelled,
                        NoShow = monthNoShow,
                        Completed = monthAppointments.Count(a => a.Status == AppointmentStatus.Completed),
                        NoShowRate = monthNoShowRate
                    });
                }
            }
            
            var overallNoShowRate = totalAppointments > 0 
                ? Math.Round((double)(cancelled + noShow) / totalAppointments * 100, 2) 
                : 0;
            
            return Ok(new
            {
                Period = new { Start = start, End = end },
                Summary = new
                {
                    TotalAppointments = totalAppointments,
                    Completed = completed,
                    Cancelled = cancelled,
                    NoShow = noShow,
                    NoShowRate = overallNoShowRate
                },
                Trend = groupedData
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения No-Show Rate");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    #endregion

    #region Advanced Clinical Metrics

    /// <summary>
    /// Трекер прогресса МКФ: сравнение начальных и текущих оценок по доменам
    /// </summary>
    [HttpGet("clinical/icf-progress-tracker")]
    public async Task<IActionResult> GetICFProgressTracker([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            // Получаем цели реабилитации с МКФ кодами
            var goals = await _context.RehabGoals
                .AsNoTracking()
                .Include(rg => rg.ICFCode)
                .Include(rg => rg.RehabPlan)
                    .ThenInclude(rp => rp.RehabilitationCourse)
                        .ThenInclude(rc => rc.Patient)
                .Where(rg => !rg.IsDeleted && 
                            rg.RehabPlan.CreatedAt >= start && 
                            rg.RehabPlan.CreatedAt <= end)
                .ToListAsync();
            
            // Группируем по категориям МКФ (b, s, d, e)
            var byCategory = goals
                .GroupBy(g => g.ICFCode.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    CategoryName = g.Key switch
                    {
                        "b" => "Функции организма",
                        "s" => "Структуры организма",
                        "d" => "Активность и участие",
                        "e" => "Факторы среды",
                        _ => g.Key
                    },
                    Goals = g.Count(),
                    AverageInitial = Math.Round(g.Average(goal => goal.InitialValue), 2),
                    AverageTarget = Math.Round(g.Average(goal => goal.TargetValue), 2),
                    AverageCurrent = g.Where(goal => goal.CurrentValue.HasValue)
                        .Select(goal => goal.CurrentValue!.Value)
                        .DefaultIfEmpty(0)
                        .Average() > 0 
                        ? Math.Round(g.Where(goal => goal.CurrentValue.HasValue)
                            .Average(goal => goal.CurrentValue!.Value), 2)
                        : (double?)null,
                    AchievedCount = g.Count(goal => goal.IsAchieved),
                    AchievementRate = Math.Round((double)g.Count(goal => goal.IsAchieved) / g.Count() * 100, 2)
                })
                .OrderBy(c => c.Category)
                .ToList();
            
            // Детализация по доменам (первые 2 символа кода)
            var byDomain = goals
                .GroupBy(g => g.ICFCode.Code.Substring(0, Math.Min(2, g.ICFCode.Code.Length)))
                .Select(g => new
                {
                    Domain = g.Key,
                    DomainName = g.First().ICFCode.Description.Split('.').FirstOrDefault() ?? g.Key,
                    Goals = g.Count(),
                    AverageInitial = Math.Round(g.Average(goal => goal.InitialValue), 2),
                    AverageTarget = Math.Round(g.Average(goal => goal.TargetValue), 2),
                    AverageCurrent = g.Where(goal => goal.CurrentValue.HasValue)
                        .Select(goal => goal.CurrentValue!.Value)
                        .DefaultIfEmpty(0)
                        .Average() > 0
                        ? Math.Round(g.Where(goal => goal.CurrentValue.HasValue)
                            .Average(goal => goal.CurrentValue!.Value), 2)
                        : (double?)null,
                    Improvement = g.Where(goal => goal.CurrentValue.HasValue)
                        .Select(goal => goal.CurrentValue!.Value - goal.InitialValue)
                        .DefaultIfEmpty(0)
                        .Average() > 0
                        ? Math.Round(g.Where(goal => goal.CurrentValue.HasValue)
                            .Average(goal => goal.CurrentValue!.Value - goal.InitialValue), 2)
                        : (double?)null
                })
                .OrderByDescending(d => d.Goals)
                .Take(10)
                .ToList();
            
            return Ok(new
            {
                Period = new { Start = start, End = end },
                TotalGoals = goals.Count,
                ByCategory = byCategory,
                ByDomain = byDomain,
                Summary = new
                {
                    TotalGoals = goals.Count,
                    AchievedGoals = goals.Count(g => g.IsAchieved),
                    OverallAchievementRate = goals.Count > 0 
                        ? Math.Round((double)goals.Count(g => g.IsAchieved) / goals.Count * 100, 2) 
                        : 0,
                    AverageImprovement = goals.Where(g => g.CurrentValue.HasValue)
                        .Select(g => g.CurrentValue!.Value - g.InitialValue)
                        .DefaultIfEmpty(0)
                        .Average() > 0
                        ? Math.Round(goals.Where(g => g.CurrentValue.HasValue)
                            .Average(g => g.CurrentValue!.Value - g.InitialValue), 2)
                        : (double?)null
                }
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения трекера прогресса МКФ");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Процент достижения целей реабилитации по отделениям
    /// </summary>
    [HttpGet("clinical/goal-achievement-rate")]
    public async Task<IActionResult> GetGoalAchievementRate([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            var goals = await _context.RehabGoals
                .AsNoTracking()
                .Include(rg => rg.RehabPlan)
                    .ThenInclude(rp => rp.RehabilitationCourse)
                        .ThenInclude(rc => rc.Patient)
                .Where(rg => !rg.IsDeleted && 
                            rg.RehabPlan.CreatedAt >= start && 
                            rg.RehabPlan.CreatedAt <= end)
                .ToListAsync();
            
            // Группируем по типам целей
            var byGoalType = goals
                .GroupBy(g => g.Type)
                .Select(g => new
                {
                    GoalType = g.Key.ToString(),
                    Total = g.Count(),
                    Achieved = g.Count(goal => goal.IsAchieved),
                    AchievementRate = Math.Round((double)g.Count(goal => goal.IsAchieved) / g.Count() * 100, 2)
                })
                .ToList();
            
            // Общая статистика
            var totalGoals = goals.Count;
            var achievedGoals = goals.Count(g => g.IsAchieved);
            var overallRate = totalGoals > 0 
                ? Math.Round((double)achievedGoals / totalGoals * 100, 2) 
                : 0;
            
            return Ok(new
            {
                Period = new { Start = start, End = end },
                Summary = new
                {
                    TotalGoals = totalGoals,
                    AchievedGoals = achievedGoals,
                    OverallAchievementRate = overallRate
                },
                ByGoalType = byGoalType
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения процента достижения целей");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Средняя длительность пребывания (Length of Stay) по диагнозам (ICD-10)
    /// </summary>
    [HttpGet("clinical/length-of-stay-by-diagnosis")]
    public async Task<IActionResult> GetLengthOfStayByDiagnosis([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-12);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            var courses = await _context.RehabilitationCourses
                .AsNoTracking()
                .Include(c => c.Patient)
                    .ThenInclude(p => p.Diagnoses)
                .Where(c => !c.IsDeleted && 
                           c.StartDate >= start && 
                           c.StartDate <= end &&
                           c.EndDate.HasValue)
                .ToListAsync();
            
            var byDiagnosis = courses
                .Where(c => c.Diagnosis != null)
                .GroupBy(c => c.Diagnosis ?? "Не указан")
                .Select(g => new
                {
                    Diagnosis = g.Key,
                    TotalCourses = g.Count(),
                    AverageLengthOfStay = Math.Round(g.Average(c => (c.EndDate!.Value - c.StartDate).TotalDays), 2),
                    MedianLengthOfStay = Math.Round(g
                        .OrderBy(c => (c.EndDate!.Value - c.StartDate).TotalDays)
                        .Skip(g.Count() / 2)
                        .Take(1)
                        .Select(c => (c.EndDate!.Value - c.StartDate).TotalDays)
                        .FirstOrDefault(), 2),
                    MinLengthOfStay = Math.Round(g.Min(c => (c.EndDate!.Value - c.StartDate).TotalDays), 2),
                    MaxLengthOfStay = Math.Round(g.Max(c => (c.EndDate!.Value - c.StartDate).TotalDays), 2)
                })
                .OrderByDescending(d => d.TotalCourses)
                .Take(20)
                .ToList();
            
            var overallAverage = courses.Any() 
                ? Math.Round(courses.Average(c => (c.EndDate!.Value - c.StartDate).TotalDays), 2)
                : 0;
            
            return Ok(new
            {
                Period = new { Start = start, End = end },
                OverallAverageLengthOfStay = overallAverage,
                TotalCourses = courses.Count,
                ByDiagnosis = byDiagnosis
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения Length of Stay по диагнозам");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    #endregion

    #region Advanced Staff Metrics

    /// <summary>
    /// Индикатор выгорания персонала: Heatmap загрузки (часы работы vs доступные часы)
    /// </summary>
    [HttpGet("staff/burnout-indicator")]
    public async Task<IActionResult> GetBurnoutIndicator([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            var staff = await _context.Staff
                .AsNoTracking()
                .Where(s => !s.IsDeleted && s.IsActive)
                .ToListAsync();
            
            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= start && 
                           a.ScheduledDateTime <= end &&
                           a.Status != AppointmentStatus.Cancelled)
                .ToListAsync();
            
            var totalDays = (end - start).TotalDays;
            var standardWorkingHoursPerDay = 8;
            var standardWorkingHoursPerWeek = 40;
            var totalAvailableHours = standardWorkingHoursPerWeek * (totalDays / 7);
            
            var staffWorkload = staff.Select(s =>
            {
                var staffAppointments = appointments.Where(a => a.StaffId == s.Id).ToList();
                var totalBookedHours = staffAppointments.Sum(a => a.DurationMinutes) / 60.0;
                var utilizationRate = totalAvailableHours > 0 
                    ? Math.Round((totalBookedHours / totalAvailableHours) * 100, 2) 
                    : 0;
                
                // Определяем уровень риска выгорания
                var burnoutRisk = utilizationRate switch
                {
                    >= 90 => "Критический",
                    >= 75 => "Высокий",
                    >= 60 => "Средний",
                    >= 40 => "Низкий",
                    _ => "Очень низкий"
                };
                
                return new
                {
                    StaffId = s.Id,
                    StaffName = $"{s.FirstName} {s.LastName}",
                    Position = s.Position,
                    TotalBookedHours = Math.Round(totalBookedHours, 2),
                    AvailableHours = Math.Round(totalAvailableHours, 2),
                    UtilizationRate = utilizationRate,
                    BurnoutRisk = burnoutRisk,
                    AppointmentCount = staffAppointments.Count
                };
            })
            .OrderByDescending(s => s.UtilizationRate)
            .ToList();
            
            var summary = new
            {
                TotalStaff = staff.Count,
                HighRiskCount = staffWorkload.Count(s => s.UtilizationRate >= 75),
                MediumRiskCount = staffWorkload.Count(s => s.UtilizationRate >= 60 && s.UtilizationRate < 75),
                LowRiskCount = staffWorkload.Count(s => s.UtilizationRate < 60),
                AverageUtilizationRate = staffWorkload.Any() 
                    ? Math.Round(staffWorkload.Average(s => s.UtilizationRate), 2) 
                    : 0
            };
            
            return Ok(new
            {
                Period = new { Start = start, End = end },
                Summary = summary,
                StaffWorkload = staffWorkload
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения индикатора выгорания персонала");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Продуктивность персонала: среднее количество процедур на смену по специалистам
    /// </summary>
    [HttpGet("staff/productivity")]
    public async Task<IActionResult> GetStaffProductivity([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;
            
            var staff = await _context.Staff
                .AsNoTracking()
                .Where(s => !s.IsDeleted && s.IsActive)
                .ToListAsync();
            
            var appointments = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= start && 
                           a.ScheduledDateTime <= end &&
                           a.Status == AppointmentStatus.Completed)
                .ToListAsync();
            
            var totalDays = (end - start).TotalDays;
            var workingDays = totalDays * 5 / 7; // Предполагаем 5 рабочих дней в неделю
            
            var productivity = staff.Select(s =>
            {
                var staffAppointments = appointments.Where(a => a.StaffId == s.Id).ToList();
                var totalProcedures = staffAppointments.Count;
                var proceduresPerShift = workingDays > 0 
                    ? Math.Round((double)totalProcedures / workingDays, 2) 
                    : 0;
                
                var totalDuration = staffAppointments.Sum(a => a.DurationMinutes);
                var averageDuration = totalProcedures > 0 
                    ? Math.Round((double)totalDuration / totalProcedures, 2) 
                    : 0;
                
                return new
                {
                    StaffId = s.Id,
                    StaffName = $"{s.FirstName} {s.LastName}",
                    Position = s.Position,
                    TotalProcedures = totalProcedures,
                    ProceduresPerShift = proceduresPerShift,
                    AverageDurationMinutes = averageDuration,
                    TotalHours = Math.Round(totalDuration / 60.0, 2)
                };
            })
            .Where(s => s.TotalProcedures > 0)
            .OrderByDescending(s => s.ProceduresPerShift)
            .ToList();
            
            var summary = new
            {
                TotalStaff = staff.Count,
                ActiveStaff = productivity.Count,
                AverageProceduresPerShift = productivity.Any() 
                    ? Math.Round(productivity.Average(s => s.ProceduresPerShift), 2) 
                    : 0,
                TotalProcedures = appointments.Count
            };
            
            return Ok(new
            {
                Period = new { Start = start, End = end },
                Summary = summary,
                Productivity = productivity
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения продуктивности персонала");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    #endregion

    #region Advanced Analytics - Extended Features

    /// <summary>
    /// Сравнение метрик между периодами
    /// </summary>
    [HttpGet("compare-periods")]
    public async Task<IActionResult> ComparePeriods(
        [FromQuery] DateTime period1Start,
        [FromQuery] DateTime period1End,
        [FromQuery] DateTime period2Start,
        [FromQuery] DateTime period2End,
        [FromQuery] string metricType = "all")
    {
        try
        {
            var period1Data = await GetPeriodMetrics(period1Start, period1End, metricType);
            var period2Data = await GetPeriodMetrics(period2Start, period2End, metricType);
            
            var comparison = new
            {
                Period1 = new { Start = period1Start, End = period1End, Data = period1Data },
                Period2 = new { Start = period2Start, End = period2End, Data = period2Data },
                Comparison = CalculateComparison(period1Data, period2Data)
            };
            
            return Ok(comparison);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка сравнения периодов");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private async Task<object> GetPeriodMetrics(DateTime start, DateTime end, string metricType)
    {
        var metrics = new Dictionary<string, object>();
        
        if (metricType == "all" || metricType == "operational")
        {
            var days = (end - start).Days;
            var bedOccupancy = await GetBedOccupancyTrend(days);
            var waitlist = await GetWaitlistConversion(start, end);
            var noShow = await GetNoShowRate(start, end, "week");
            
            metrics["BedOccupancy"] = bedOccupancy;
            metrics["WaitlistConversion"] = waitlist;
            metrics["NoShowRate"] = noShow;
        }
        
        if (metricType == "all" || metricType == "clinical")
        {
            var icf = await GetICFProgressTracker(start, end);
            var goals = await GetGoalAchievementRate(start, end);
            var los = await GetLengthOfStayByDiagnosis(start, end);
            
            metrics["ICFProgress"] = icf;
            metrics["GoalAchievement"] = goals;
            metrics["LengthOfStay"] = los;
        }
        
        if (metricType == "all" || metricType == "staff")
        {
            var burnout = await GetBurnoutIndicator(start, end);
            var productivity = await GetStaffProductivity(start, end);
            
            metrics["BurnoutIndicator"] = burnout;
            metrics["Productivity"] = productivity;
        }
        
        return metrics;
    }

    private object CalculateComparison(object period1, object period2)
    {
        var comparison = new Dictionary<string, object>();
        
        if (period1 is Dictionary<string, object> dict1 && period2 is Dictionary<string, object> dict2)
        {
            foreach (var key in dict1.Keys.Intersect(dict2.Keys))
            {
                var val1 = ExtractNumericValue(dict1[key]);
                var val2 = ExtractNumericValue(dict2[key]);
                
                if (val1.HasValue && val2.HasValue)
                {
                    var change = val2.Value - val1.Value;
                    var changePercent = val1.Value != 0 ? (change / val1.Value) * 100 : 0;
                    
                    comparison[key] = new
                    {
                        Period1 = val1.Value,
                        Period2 = val2.Value,
                        Change = change,
                        ChangePercent = Math.Round(changePercent, 2),
                        Trend = change > 0 ? "up" : change < 0 ? "down" : "stable"
                    };
                }
            }
        }
        
        return comparison;
    }

    private double? ExtractNumericValue(object value)
    {
        if (value is double d) return d;
        if (value is int i) return i;
        if (value is decimal dec) return (double)dec;
        if (value is float f) return f;
        return null;
    }

    /// <summary>
    /// Real-time dashboard metrics
    /// </summary>
    [HttpGet("realtime")]
    public async Task<IActionResult> GetRealTimeMetrics()
    {
        try
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            
            var realTimeData = new
            {
                Timestamp = now,
                Today = new
                {
                    AppointmentsScheduled = await _context.Appointments
                        .AsNoTracking()
                        .CountAsync(a => !a.IsDeleted && 
                                       a.ScheduledDateTime.Date == today),
                    AppointmentsCompleted = await _context.Appointments
                        .AsNoTracking()
                        .CountAsync(a => !a.IsDeleted && 
                                       a.ScheduledDateTime.Date == today &&
                                       a.Status == AppointmentStatus.Completed),
                    AppointmentsInProgress = await _context.Appointments
                        .AsNoTracking()
                        .CountAsync(a => !a.IsDeleted && 
                                       a.ScheduledDateTime.Date == today &&
                                       a.Status == AppointmentStatus.InProgress),
                    OccupiedBeds = await _context.BedOccupancies
                        .AsNoTracking()
                        .CountAsync(bo => !bo.IsDeleted && bo.DischargeDate == null),
                    ActiveCourses = await _context.RehabilitationCourses
                        .AsNoTracking()
                        .CountAsync(c => !c.IsDeleted && c.Status == CourseStatus.Active)
                },
                CurrentHour = new
                {
                    Appointments = await _context.Appointments
                        .AsNoTracking()
                        .CountAsync(a => !a.IsDeleted && 
                                       a.ScheduledDateTime >= now.AddHours(-1) &&
                                       a.ScheduledDateTime <= now)
                }
            };
            
            return Ok(realTimeData);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка получения real-time метрик");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Экспорт в CSV
    /// </summary>
    [HttpGet("export/{reportType}/csv")]
    public async Task<IActionResult> ExportToCsv(
        [FromRoute] string reportType,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        try
        {
            object reportData = reportType.ToLower() switch
            {
                "operational" => await GetOperationalReportData(startDate, endDate),
                "clinical" => await GetClinicalReportData(startDate, endDate),
                "bed-occupancy" => await GetBedOccupancyTrendData(startDate, endDate),
                "waitlist-conversion" => await GetWaitlistConversionData(startDate, endDate),
                "no-show-rate" => await GetNoShowRateData(startDate, endDate),
                "icf-progress" => await GetICFProgressData(startDate, endDate),
                "goal-achievement" => await GetGoalAchievementData(startDate, endDate),
                "length-of-stay" => await GetLengthOfStayData(startDate, endDate),
                "burnout-indicator" => await GetBurnoutIndicatorData(startDate, endDate),
                "productivity" => await GetProductivityData(startDate, endDate),
                _ => throw new ArgumentException($"Неизвестный тип отчета: {reportType}")
            };

            var csv = ConvertToCsv(reportData);
            var bytes = Encoding.UTF8.GetBytes(csv);
            
            var start = startDate?.ToString("yyyyMMdd") ?? "all";
            var end = endDate?.ToString("yyyyMMdd") ?? "all";
            var fileName = $"report-{reportType}-{start}-{end}.csv";
            
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка экспорта в CSV");
            return StatusCode(500, new { message = $"Ошибка при экспорте отчета: {ex.Message}" });
        }
    }

    private string ConvertToCsv(object data)
    {
        var sb = new StringBuilder();
        
        if (data is IEnumerable<object> enumerable)
        {
            var first = enumerable.FirstOrDefault();
            if (first != null)
            {
                var props = first.GetType().GetProperties();
                sb.AppendLine(string.Join(",", props.Select(p => p.Name)));
                
                foreach (var item in enumerable)
                {
                    var values = props.Select(p => 
                    {
                        var val = p.GetValue(item);
                        return val?.ToString()?.Replace(",", ";") ?? "";
                    });
                    sb.AppendLine(string.Join(",", values));
                }
            }
        }
        else
        {
            var props = data.GetType().GetProperties();
            foreach (var prop in props)
            {
                var val = prop.GetValue(data);
                sb.AppendLine($"{prop.Name},{val}");
            }
        }
        
        return sb.ToString();
    }

    private async Task<object> GetOperationalReportData(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;
        var days = (end - start).Days;
        
        var bedOccupancy = await GetBedOccupancyTrend(days);
        var waitlist = await GetWaitlistConversion(start, end);
        var noShow = await GetNoShowRate(start, end, "week");
        
        return new { BedOccupancy = bedOccupancy, WaitlistConversion = waitlist, NoShowRate = noShow };
    }

    private async Task<object> GetClinicalReportData(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-6);
        var end = endDate ?? DateTime.UtcNow;
        
        var icfProgress = await GetICFProgressTracker(start, end);
        var goalAchievement = await GetGoalAchievementRate(start, end);
        var lengthOfStay = await GetLengthOfStayByDiagnosis(start, end);
        
        return new { ICFProgress = icfProgress, GoalAchievement = goalAchievement, LengthOfStay = lengthOfStay };
    }

    private async Task<object> GetBedOccupancyTrendData(DateTime? startDate, DateTime? endDate)
    {
        var days = (endDate ?? DateTime.UtcNow).Subtract(startDate ?? DateTime.UtcNow.AddDays(-30)).Days;
        return await GetBedOccupancyTrend(days);
    }

    private async Task<object> GetWaitlistConversionData(DateTime? startDate, DateTime? endDate)
    {
        return await GetWaitlistConversion(startDate, endDate);
    }

    private async Task<object> GetNoShowRateData(DateTime? startDate, DateTime? endDate)
    {
        return await GetNoShowRate(startDate, endDate, "week");
    }

    private async Task<object> GetICFProgressData(DateTime? startDate, DateTime? endDate)
    {
        return await GetICFProgressTracker(startDate, endDate);
    }

    private async Task<object> GetGoalAchievementData(DateTime? startDate, DateTime? endDate)
    {
        return await GetGoalAchievementRate(startDate, endDate);
    }

    private async Task<object> GetLengthOfStayData(DateTime? startDate, DateTime? endDate)
    {
        return await GetLengthOfStayByDiagnosis(startDate, endDate);
    }

    private async Task<object> GetBurnoutIndicatorData(DateTime? startDate, DateTime? endDate)
    {
        return await GetBurnoutIndicator(startDate, endDate);
    }

    private async Task<object> GetProductivityData(DateTime? startDate, DateTime? endDate)
    {
        return await GetStaffProductivity(startDate, endDate);
    }

    #endregion
}

