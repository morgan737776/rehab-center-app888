using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Enums;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "StaffOnly")]
public class ReportsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IReportExportService _exportService;
    private readonly IExportService _dataExportService;
    private readonly IAuditService _auditService;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;

    public ReportsController(
        RehabCenterDbContext context,
        IReportExportService exportService,
        IExportService dataExportService,
        IAuditService auditService,
        ICacheService cache,
        IConfiguration configuration)
    {
        _context = context;
        _exportService = exportService;
        _dataExportService = dataExportService;
        _auditService = auditService;
        _cache = cache;
        _configuration = configuration;
    }

    /// <summary>
    /// Получить статистику по социальному мониторингу
    /// </summary>
    [HttpGet("social-monitoring")]
    public async Task<IActionResult> GetSocialMonitoringStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-3);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            // Кэширование отчетов (TTL 1 час)
            var cacheKey = $"reports:social-monitoring:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }

            // Общая статистика по звонкам
            var totalCalls = await _context.CallRecords
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(cr => !cr.IsDeleted && cr.CallDateTime >= start && cr.CallDateTime <= end)
                .CountAsync();

            var callsByStatus = await _context.CallRecords
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(cr => !cr.IsDeleted && cr.CallDateTime >= start && cr.CallDateTime <= end)
                .GroupBy(cr => cr.Status)
                .Select(g => new
                {
                    Status = g.Key.ToString(),
                    Count = g.Count()
                })
                .ToListAsync();

            // Статистика по комиссиям
            var totalAppointments = await _context.CommitteeAppointments
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(ca => !ca.IsDeleted && ca.ScheduledDateTime >= start && ca.ScheduledDateTime <= end)
                .CountAsync();

            var appointmentsByType = await _context.CommitteeAppointments
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(ca => !ca.IsDeleted && ca.ScheduledDateTime >= start && ca.ScheduledDateTime <= end)
                .GroupBy(ca => ca.CommitteeType)
                .Select(g => new
                {
                    CommitteeType = g.Key.ToString(),
                    Total = g.Count(),
                    Passed = g.Count(ca => ca.IsPassed == true),
                    Rejected = g.Count(ca => ca.IsPassed == false),
                    Pending = g.Count(ca => ca.IsPassed == null && ca.Status == Core.Enums.CommitteeAppointmentStatus.Scheduled)
                })
                .ToListAsync();

            // Конверсия: звонки -> ОК -> ВК -> ЭМК
            var callsPassedScreening = await _context.CallRecords
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(cr => !cr.IsDeleted && 
                           cr.CallDateTime >= start && 
                           cr.CallDateTime <= end &&
                           cr.Status == CallRecordStatus.ScreeningPassed)
                .CountAsync();

            var callsPassedMedicalCommission = await _context.CallRecords
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(cr => !cr.IsDeleted && 
                           cr.CallDateTime >= start && 
                           cr.CallDateTime <= end &&
                           cr.Status == CallRecordStatus.MedicalCommissionPassed)
                .CountAsync();

            var emkCreated = await _context.CallRecords
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(cr => !cr.IsDeleted && 
                           cr.CallDateTime >= start && 
                           cr.CallDateTime <= end &&
                           cr.PatientId != null)
                .CountAsync();

            // Лист ожидания
            var waitingListCount = await _context.WaitingListEntries
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(wle => !wle.IsDeleted && wle.IsActive && wle.AddedDate >= start && wle.AddedDate <= end)
                .CountAsync();

            // Чёрный список
            var blacklistCount = await _context.Blacklists
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(b => !b.IsDeleted && b.IsActive && b.AddedDate >= start && b.AddedDate <= end)
                .CountAsync();

            // Статистика по дням
            var allCalls = await _context.CallRecords
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(cr => !cr.IsDeleted && cr.CallDateTime >= start && cr.CallDateTime <= end)
                .Select(cr => new
                {
                    Date = cr.CallDateTime.Date,
                    Status = cr.Status
                })
                .ToListAsync();

            var dailyStats = allCalls
                .GroupBy(cr => cr.Date)
                .Select(g => new
                {
                    Date = g.Key.ToString("yyyy-MM-dd"),
                    TotalCalls = g.Count(),
                    NewCalls = g.Count(cr => cr.Status == CallRecordStatus.New),
                    ScreeningScheduled = g.Count(cr => cr.Status == CallRecordStatus.ScreeningAssigned),
                    MedicalCommissionScheduled = g.Count(cr => cr.Status == CallRecordStatus.MedicalCommissionAssigned)
                })
                .OrderBy(s => s.Date)
                .ToList();

            var result = new
            {
                Period = new
                {
                    Start = start,
                    End = end
                },
                TotalCalls = totalCalls,
                CallsByStatus = callsByStatus,
                Conversion = new
                {
                    TotalCalls = totalCalls,
                    PassedScreening = callsPassedScreening,
                    PassedMedicalCommission = callsPassedMedicalCommission,
                    EMRCreated = emkCreated,
                    ScreeningConversionRate = totalCalls > 0 ? Math.Round((double)callsPassedScreening / totalCalls * 100, 2) : 0,
                    MedicalCommissionConversionRate = callsPassedScreening > 0 ? Math.Round((double)callsPassedMedicalCommission / callsPassedScreening * 100, 2) : 0,
                    OverallConversionRate = totalCalls > 0 ? Math.Round((double)emkCreated / totalCalls * 100, 2) : 0
                },
                Appointments = new
                {
                    Total = totalAppointments,
                    ByType = appointmentsByType
                },
                WaitingList = new
                {
                    ActiveCount = waitingListCount
                },
                Blacklist = new
                {
                    TotalAdded = blacklistCount
                },
                DailyStatistics = dailyStats
            };

            // Кэшируем результат на 1 час
            var ttlHours = _configuration.GetValue<int>("Cache:ReportsTTLHours", 1);
            await _cache.SetWithTagsAsync(
                cacheKey,
                result,
                new[] { "reports", "social-monitoring" },
                TimeSpan.FromHours(ttlHours));

            return Ok(result);
        }
        catch (Exception ex)
        {
            // Логируем детали ошибки для диагностики
            var errorDetails = ex.Message;
            if (ex.InnerException != null)
                errorDetails += $" | Inner: {ex.InnerException.Message}";
            if (ex.StackTrace != null)
                errorDetails += $" | Stack: {ex.StackTrace.Substring(0, Math.Min(500, ex.StackTrace.Length))}";
            
            Debug.WriteLine($"ReportsController.GetSocialMonitoringStatistics Error: {errorDetails}");
            
            return StatusCode(500, new { message = "Ошибка при получении статистики социального мониторинга", error = errorDetails });
        }
    }

    [HttpGet("staff-workload")]
    public async Task<IActionResult> GetStaffWorkload([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var staffWorkload = await _context.Staff
            .Where(s => !s.IsDeleted && s.IsActive)
            .Select(s => new
            {
                StaffId = s.Id,
                StaffName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                s.Position,
                TotalAppointments = s.Appointments
                    .Count(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end &&
                               a.Status != Core.Enums.AppointmentStatus.Cancelled),
                CompletedAppointments = s.Appointments
                    .Count(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end &&
                               a.Status == Core.Enums.AppointmentStatus.Completed),
                TotalHours = s.Appointments
                    .Where(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end &&
                               a.Status == Core.Enums.AppointmentStatus.Completed)
                    .Sum(a => (double)a.DurationMinutes / 60),
                NoShowCount = s.Appointments
                    .Count(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end &&
                               a.Status == Core.Enums.AppointmentStatus.NoShow)
            })
            .Where(s => s.TotalAppointments > 0)
            .OrderByDescending(s => s.TotalAppointments)
            .ToListAsync();

        return Ok(staffWorkload);
    }

    [HttpGet("program-effectiveness")]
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
                completedCourses = g.Count(c => c.Status == Core.Enums.CourseStatus.Completed),
                activeCourses = g.Count(c => c.Status == Core.Enums.CourseStatus.Active),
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
                            // Упрощенный расчет улучшения (можно улучшить в зависимости от типа метрики)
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

    [HttpGet("bed-statistics")]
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

    [HttpGet("patient-progress")]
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

    [HttpGet("course-predictions")]
    public async Task<IActionResult> GetCoursePredictions([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-12);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var completedCourses = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted && 
                       c.StartDate >= start && 
                       c.StartDate <= end &&
                       c.Status == Core.Enums.CourseStatus.Completed &&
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

    [HttpGet("risk-patients")]
    public async Task<IActionResult> GetRiskPatients()
    {
        var activeCourses = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active)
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
                NoShowCount = c.Appointments.Count(a => !a.IsDeleted && a.Status == Core.Enums.AppointmentStatus.NoShow),
                HasBaselineMetrics = c.Patient.ProgressMetrics.Any(m => m.IsBaseline),
                RiskScore = CalculateRiskScore(c),
                RiskLevel = GetRiskLevel(CalculateRiskScore(c)),
                Recommendations = GetRecommendations(c)
            })
            .Where(r => r.RiskScore > 30) // Порог риска
            .OrderByDescending(r => r.RiskScore)
            .ToList();

        return Ok(riskPatients);
    }

    [HttpGet("trends")]
    public async Task<IActionResult> GetTrends([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, [FromQuery] string metric = "all")
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-6);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var trends = new List<object>();
        
        // Тренд пациентов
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

        // Тренд назначений
        if (metric == "all" || metric == "appointments")
        {
            var appointmentTrends = await _context.Appointments
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= start && 
                           a.ScheduledDateTime <= end &&
                           a.Status != Core.Enums.AppointmentStatus.Cancelled)
                .GroupBy(a => new { Year = a.ScheduledDateTime.Year, Month = a.ScheduledDateTime.Month })
                .Select(g => new
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Appointments = g.Count(),
                    Completed = g.Count(a => a.Status == Core.Enums.AppointmentStatus.Completed),
                    Metric = "appointments"
                })
                .ToListAsync();
            trends.AddRange(appointmentTrends);
        }

        // Тренд курсов
        if (metric == "all" || metric == "courses")
        {
            var courseTrends = await _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.StartDate >= start && c.StartDate <= end)
                .GroupBy(c => new { Year = c.StartDate.Year, Month = c.StartDate.Month })
                .Select(g => new
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                    Courses = g.Count(),
                    Completed = g.Count(c => c.Status == Core.Enums.CourseStatus.Completed),
                    Metric = "courses"
                })
                .ToListAsync();
            trends.AddRange(courseTrends);
        }

        return Ok(trends.OrderBy(t => ((dynamic)t).Date));
    }

    private static double CalculatePredictedDuration(Core.Entities.RehabilitationCourse course)
    {
        // Простая модель прогнозирования на основе исторических данных
        // В реальности можно использовать ML модель
        var baseDuration = 30.0; // Базовый срок 30 дней
        
        // Корректировка в зависимости от программы
        if (course.RehabProgram != null)
        {
            baseDuration += 5; // Примерная корректировка
        }

        // Корректировка в зависимости от возраста пациента
        if (course.Patient != null)
        {
            var age = DateTime.UtcNow.Year - course.Patient.DateOfBirth.Year;
            if (age > 70) baseDuration += 10;
            else if (age > 60) baseDuration += 5;
        }

        return baseDuration;
    }

    private static double CalculateRiskScore(Core.Entities.RehabilitationCourse course)
    {
        var riskScore = 0.0;

        // Риск из-за пропусков
        var noShowCount = course.Appointments?.Count(a => !a.IsDeleted && a.Status == Core.Enums.AppointmentStatus.NoShow) ?? 0;
        riskScore += noShowCount * 10;

        // Риск из-за длительности курса
        var daysSinceStart = (DateTime.UtcNow - course.StartDate).TotalDays;
        var plannedDuration = course.PlannedEndDate.HasValue 
            ? (course.PlannedEndDate.Value - course.StartDate).TotalDays 
            : 30; // По умолчанию 30 дней
        if (daysSinceStart > plannedDuration * 0.8)
        {
            riskScore += 20;
        }

        // Риск из-за отсутствия базовых метрик
        if (course.Patient?.ProgressMetrics == null || 
            !course.Patient.ProgressMetrics.Any(m => !m.IsDeleted && m.IsBaseline))
        {
            riskScore += 15;
        }

        return Math.Min(riskScore, 100); // Максимум 100
    }

    private static double CalculateCompletionProbability(Core.Entities.RehabilitationCourse course)
    {
        var probability = 100.0;

        // Снижение вероятности из-за рисков
        var riskScore = CalculateRiskScore(course);
        probability -= riskScore * 0.5;

        // Снижение из-за пропусков
        var noShowCount = course.Appointments?.Count(a => !a.IsDeleted && a.Status == Core.Enums.AppointmentStatus.NoShow) ?? 0;
        probability -= noShowCount * 5;

        return Math.Max(probability, 0);
    }

    private static string GetRiskLevel(double riskScore)
    {
        if (riskScore >= 70) return "Высокий";
        if (riskScore >= 40) return "Средний";
        return "Низкий";
    }

    private static List<string> GetRecommendations(Core.Entities.RehabilitationCourse course)
    {
        var recommendations = new List<string>();

        var noShowCount = course.Appointments?.Count(a => !a.IsDeleted && a.Status == Core.Enums.AppointmentStatus.NoShow) ?? 0;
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

            // Ограничиваем диапазон дат до 365 дней для производительности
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

            // Статистика по дням - оптимизировано: загружаем все данные один раз
            var dailyOccupancy = new List<object>();
            var currentDate = DateTimeHelper.GetDateUtc(start);
            var reportEndDate = DateTimeHelper.GetDateUtc(end);
            var totalBeds = beds.Count;
            
            // Загружаем все occupancies для быстрого подсчета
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

            // Койки по палатам
            var bedsByWard = beds
                .Where(b => b.Ward != null)
                .GroupBy(b => b.Ward!.Name)
                .Select(g => new
                {
                    wardName = g.Key,
                    totalBeds = g.Count(),
                    occupied = g.Count(b => b.Occupancies != null && b.Occupancies.Any(bo => !bo.IsDeleted && bo.DischargeDate == null)),
                    turnover = g.SelectMany(b => b.Occupancies ?? Enumerable.Empty<Core.Entities.BedOccupancy>())
                        .Where(bo => !bo.IsDeleted && bo.DischargeDate.HasValue)
                        .Count() / (double)Math.Max(g.Count(), 1)
                })
                .ToList();

            // Причины выписки
            var dischargeReasons = occupancies
                .Where(bo => bo.DischargeDate.HasValue)
                .GroupBy(bo => "Выписка")
                .Select(g => new
                {
                    reason = g.Key,
                    count = g.Count()
                })
                .ToList();

            // Распределение сроков пребывания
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
                dischargeReasons,
                lengthOfStayDistribution
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            // Логируем ошибку для отладки
            return StatusCode(500, new { message = $"Ошибка при получении статистики: {ex.Message}", details = ex.StackTrace });
        }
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

        // Использование расписания
        var totalSlots = appointments.Count;
        var completedSlots = appointments.Count(a => a.Status == Core.Enums.AppointmentStatus.Completed);
        var averageUtilization = totalSlots > 0 ? (completedSlots / (double)totalSlots) * 100 : 0;

        var peakUtilization = appointments
            .GroupBy(a => DateTimeHelper.GetDateUtc(a.ScheduledDateTime))
            .Select(g => (g.Count(a => a.Status == Core.Enums.AppointmentStatus.Completed) / (double)Math.Max(g.Count(), 1)) * 100)
            .DefaultIfEmpty(0)
            .Max();

        // Метрики производительности
        var completedAppointments = appointments
            .Where(a => a.Status == Core.Enums.AppointmentStatus.Completed && 
                       a.ActualStartTime.HasValue && 
                       a.ActualEndTime.HasValue)
            .ToList();

        var averageProcedureDuration = completedAppointments.Any()
            ? completedAppointments.Average(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalMinutes)
            : 0;

        var onTimeAppointments = appointments.Count(a => 
            a.Status == Core.Enums.AppointmentStatus.Completed &&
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
            .CountAsync(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active);

        var completedCourses = courses.Count(c => c.Status == Core.Enums.CourseStatus.Completed);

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
    /// Статистика по оборудованию
    /// </summary>
    [HttpGet("equipment/statistics")]
    public async Task<IActionResult> GetEquipmentStatistics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
        var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

        var resources = await _context.Resources
            .Where(r => !r.IsDeleted)
            .Include(r => r.Appointments.Where(a => !a.IsDeleted && 
                                                    a.ScheduledDateTime >= start && 
                                                    a.ScheduledDateTime <= end))
            .ToListAsync();

        // Использование оборудования
        var equipmentUsage = resources.Select(r => new
        {
            resourceId = r.Id,
            resourceName = r.Name,
            usageCount = r.Appointments.Count,
            totalHours = r.Appointments
                .Where(a => a.ActualStartTime.HasValue && a.ActualEndTime.HasValue)
                .Sum(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalHours),
            usagePercentage = resources.Count > 0 ? (r.Appointments.Count / (double)resources.Sum(res => res.Appointments.Count)) * 100 : 0
        }).ToList();

        // Использование во времени (по дням)
        var usageOverTime = new List<object>();
        var currentDate = DateTimeHelper.GetDateUtc(start);
        var reportEndDate = DateTimeHelper.GetDateUtc(end);
        while (currentDate <= reportEndDate)
        {
            var currentDateStart = currentDate;
            var currentDateEnd = currentDate.AddDays(1);
            var dayAppointments = await _context.Appointments
                .Where(a => !a.IsDeleted && 
                           a.ScheduledDateTime >= currentDateStart &&
                           a.ScheduledDateTime < currentDateEnd &&
                           a.ResourceId != null)
                .ToListAsync();

            var inUse = dayAppointments
                .Count(a => a.Status == Core.Enums.AppointmentStatus.InProgress ||
                           (a.Status == Core.Enums.AppointmentStatus.Completed &&
                            a.ActualStartTime.HasValue && 
                            a.ActualEndTime.HasValue &&
                            currentDate >= DateTimeHelper.GetDateUtc(a.ActualStartTime.Value) &&
                            currentDate <= DateTimeHelper.GetDateUtc(a.ActualEndTime.Value)));

            var available = resources.Count(r => r.AvailabilityStatus == ResourceAvailabilityStatus.Available);
            var maintenance = resources.Count(r => r.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance);

            usageOverTime.Add(new
            {
                date = currentDate.ToString("yyyy-MM-dd"),
                inUse,
                available,
                maintenance
            });
            currentDate = currentDate.AddDays(1);
        }

        // График обслуживания (упрощенный)
        var maintenanceSchedule = resources
            .Where(r => r.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance || !string.IsNullOrEmpty(r.Description))
            .Select(r => new
            {
                resourceId = r.Id,
                resourceName = r.Name,
                lastMaintenance = r.UpdatedAt,
                nextMaintenance = r.UpdatedAt.HasValue ? r.UpdatedAt.Value.AddMonths(6) : DateTime.UtcNow.AddMonths(6), // Примерно через 6 месяцев
                status = r.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance ? "Overdue" : 
                        r.UpdatedAt.HasValue && r.UpdatedAt.Value.AddMonths(5) < DateTime.UtcNow ? "Due Soon" : "OK"
            })
            .ToList();

        var result = new
        {
            equipmentUsage,
            usageOverTime,
            maintenanceSchedule
        };

        return Ok(result);
    }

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
            // Получаем данные отчета в зависимости от типа
            object reportData = reportType.ToLower() switch
            {
                "inpatient" => await GetInpatientReportData(startDate, endDate),
                "mobile-rehab" => await GetMobileRehabReportData(startDate, endDate),
                "patients" => await GetPatientsReportData(startDate, endDate),
                "staff" => await GetStaffReportData(startDate, endDate),
                "equipment" => await GetEquipmentReportData(startDate, endDate),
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
        
        var detailed = await GetDetailedBedStatistics(startDate, endDate);
        if (detailed is OkObjectResult detailedOk)
        {
            return detailedOk.Value ?? new { };
        }
        
        return new { };
    }

    private async Task<object> GetMobileRehabReportData(DateTime? startDate, DateTime? endDate)
    {
        // Здесь нужно получить данные из мобильной реабилитации
        // Пока возвращаем пустой объект
        return new
        {
            totalVisits = 0,
            completedVisits = 0
        };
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
        
        var detailed = await GetDetailedStaffStatistics(startDate, endDate);
        if (detailed is OkObjectResult detailedOk)
        {
            return detailedOk.Value ?? new { };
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

    [HttpGet("export/patients/excel")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> ExportPatientsToExcel([FromQuery] List<Guid>? patientIds = null)
    {
        try
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            var ipAddress = Request.Headers.ContainsKey("X-Forwarded-For")
                ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
                : HttpContext.Connection.RemoteIpAddress?.ToString();

            var excelBytes = await _dataExportService.ExportPatientsToExcelAsync(patientIds);

            await _auditService.LogExportAsync(userId, "Excel", "Patient", new Dictionary<string, object> { ["PatientIds"] = patientIds?.Count ?? 0 }, ipAddress);

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                $"patients-{DateTime.UtcNow:yyyy-MM-dd}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка экспорта", error = ex.Message });
        }
    }

    [HttpGet("export/patients/csv")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> ExportPatientsToCsv([FromQuery] List<Guid>? patientIds = null)
    {
        try
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            var ipAddress = Request.Headers.ContainsKey("X-Forwarded-For")
                ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
                : HttpContext.Connection.RemoteIpAddress?.ToString();

            var csvBytes = await _dataExportService.ExportPatientsToCsvAsync(patientIds);

            await _auditService.LogExportAsync(userId, "CSV", "Patient", new Dictionary<string, object> { ["PatientIds"] = patientIds?.Count ?? 0 }, ipAddress);

            return File(csvBytes, "text/csv", $"patients-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка экспорта", error = ex.Message });
        }
    }

    [HttpGet("export/schedule/ical")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> ExportScheduleToICal(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] Guid? staffId = null)
    {
        try
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            var ipAddress = Request.Headers.ContainsKey("X-Forwarded-For")
                ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
                : HttpContext.Connection.RemoteIpAddress?.ToString();

            var icalBytes = await _dataExportService.ExportScheduleToICalAsync(startDate, endDate, staffId);

            await _auditService.LogExportAsync(userId, "iCal", "Schedule", 
                new Dictionary<string, object> { ["StartDate"] = startDate, ["EndDate"] = endDate, ["StaffId"] = staffId?.ToString() ?? "" }, ipAddress);

            return File(icalBytes, "text/calendar", $"schedule-{DateTime.UtcNow:yyyy-MM-dd}.ics");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка экспорта", error = ex.Message });
        }
    }

    [HttpGet("export/statistics/pdf")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> ExportStatisticsToPdf([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
            var end = endDate ?? DateTime.UtcNow;

            var statistics = new Dictionary<string, object>
            {
                ["Всего пациентов"] = await _context.Patients.CountAsync(p => !p.IsDeleted),
                ["Активных курсов"] = await _context.RehabilitationCourses.CountAsync(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active),
                ["Назначений"] = await _context.Appointments.CountAsync(a => !a.IsDeleted && a.ScheduledDateTime >= start && a.ScheduledDateTime <= end)
            };

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            var ipAddress = Request.Headers.ContainsKey("X-Forwarded-For")
                ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
                : HttpContext.Connection.RemoteIpAddress?.ToString();

            var pdfBytes = await _dataExportService.ExportStatisticsToPdfAsync(statistics);

            await _auditService.LogExportAsync(userId, "PDF", "Statistics", 
                new Dictionary<string, object> { ["StartDate"] = start, ["EndDate"] = end }, ipAddress);

            return File(pdfBytes, "application/pdf", $"statistics-{DateTime.UtcNow:yyyy-MM-dd}.pdf");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка экспорта", error = ex.Message });
        }
    }

    [HttpGet("export/emk/fhir/{patientId}")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> ExportEMKToFHIR(Guid patientId)
    {
        try
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            var ipAddress = Request.Headers.ContainsKey("X-Forwarded-For")
                ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
                : HttpContext.Connection.RemoteIpAddress?.ToString();

            var fhirJson = await _dataExportService.ExportEMKToFHIRAsync(patientId);

            await _auditService.LogExportAsync(userId, "FHIR", "EMK", 
                new Dictionary<string, object> { ["PatientId"] = patientId.ToString() }, ipAddress);

            return Content(fhirJson, "application/json");
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка экспорта", error = ex.Message });
        }
    }

    [HttpGet("export/social-monitoring/excel")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> ExportSocialMonitoringToExcel([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
            var ipAddress = Request.Headers.ContainsKey("X-Forwarded-For")
                ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
                : HttpContext.Connection.RemoteIpAddress?.ToString();

            var excelBytes = await _dataExportService.ExportSocialMonitoringToExcelAsync(startDate, endDate);

            await _auditService.LogExportAsync(userId, "Excel", "SocialMonitoring", 
                new Dictionary<string, object> { ["StartDate"] = startDate?.ToString() ?? "", ["EndDate"] = endDate?.ToString() ?? "" }, ipAddress);

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                $"social-monitoring-{DateTime.UtcNow:yyyy-MM-dd}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка экспорта", error = ex.Message });
        }
    }
}

