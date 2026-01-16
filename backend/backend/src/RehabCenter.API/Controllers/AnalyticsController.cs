using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;
using RehabCenter.Application.Services;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using System.Linq;
using RehabCenter.Application.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/analytics")]
[Authorize(Roles = "Admin,HeadOfDepartment,ChiefPhysician,Manager")]
public class AnalyticsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IReportExportService _exportService;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;

    public AnalyticsController(
        RehabCenterDbContext context, 
        IReportExportService exportService,
        ICacheService cache,
        IConfiguration configuration)
    {
        _context = context;
        _exportService = exportService;
        _cache = cache;
        _configuration = configuration;
    }

    /// <summary>
    /// Обзор аналитики (сводная информация)
    /// </summary>
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            // Кэширование аналитики (TTL 30 минут)
            var cacheKey = $"analytics:overview:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }

            // Основные показатели
            var totalPatients = await _context.Patients
                .AsNoTracking() // Оптимизация: read-only запрос
                .CountAsync(p => !p.IsDeleted);
            var activePatients = await _context.RehabilitationCourses
                .AsNoTracking() // Оптимизация: read-only запрос
                .CountAsync(c => !c.IsDeleted && c.Status == CourseStatus.Active);
            
            var totalAppointments = await _context.Appointments
                .AsNoTracking() // Оптимизация: read-only запрос
                .CountAsync(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end);
            
            var completedAppointments = await _context.Appointments
                .AsNoTracking() // Оптимизация: read-only запрос
                .CountAsync(a => !a.IsDeleted && 
                               a.ScheduledDateTime >= start && 
                               a.ScheduledDateTime <= end &&
                               a.Status == AppointmentStatus.Completed);

            // Финансовые показатели
            var totalRevenue = await _context.Invoices
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(i => !i.IsDeleted && 
                           i.IssueDate >= start && 
                           i.IssueDate <= end &&
                           (i.Status == InvoiceStatus.Paid || 
                            i.Status == InvoiceStatus.Issued ||
                            i.Status == InvoiceStatus.PartiallyPaid))
                .SumAsync(i => i.TotalAmount);

            // Статистика по кроватям
            var totalBeds = await _context.Beds
                .AsNoTracking() // Оптимизация: read-only запрос
                .CountAsync(b => !b.IsDeleted);
            var occupiedBeds = await _context.Beds
                .AsNoTracking() // Оптимизация: read-only запрос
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
                        : 0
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

            // Кэшируем результат на 30 минут
            var ttlMinutes = _configuration.GetValue<int>("Cache:AnalyticsTTLMinutes", 30);
            await _cache.SetWithTagsAsync(
                cacheKey,
                result,
                new[] { "analytics", "overview" },
                TimeSpan.FromMinutes(ttlMinutes));

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении обзора аналитики", error = ex.Message });
        }
    }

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

            // Доходы из счетов
            var invoices = await _context.Invoices
                .Where(i => !i.IsDeleted && i.IssueDate >= start && i.IssueDate <= end)
                .ToListAsync();

            var totalRevenue = invoices.Where(i => i.Status == InvoiceStatus.Paid || 
                                                   i.Status == InvoiceStatus.Issued ||
                                                   i.Status == InvoiceStatus.PartiallyPaid)
                .Sum(i => i.TotalAmount);

            // Расходы из платежей
            var payments = await _context.Payments
                .Where(p => !p.IsDeleted && p.PaymentDate >= start && p.PaymentDate <= end)
                .ToListAsync();

            // Расходы на персонал (на основе активного персонала)
            var activeStaffCount = await _context.Staff
                .Where(s => !s.IsDeleted && s.IsActive)
                .CountAsync();
            var staffExpenses = activeStaffCount * 50000m; // Примерная зарплата

            // Расходы на операционные нужды (30% от платежей на расходные материалы)
            var operationalExpenses = payments.Where(p => p.Status == PaymentStatus.Completed)
                .Sum(p => p.Amount) * 0.3m;

            var totalExpenses = staffExpenses + operationalExpenses;
            var netProfit = totalRevenue - totalExpenses;
            
            // Если нет счетов, возвращаем структуру с базовыми расходами на персонал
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

            // Доходы по услугам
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

            // Доходы по месяцам
            var revenueByMonth = invoices
                .GroupBy(i => new { Year = i.IssueDate.Year, Month = i.IssueDate.Month })
                .Select(g => new
                {
                    Month = $"{g.Key.Year}-{g.Key.Month:D2}",
                    Revenue = g.Sum(i => i.TotalAmount),
                    Expenses = g.Key.Month * 100000m, // Упрощенный расчет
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
            // Если параметры не переданы, используем значения по умолчанию
            var now = DateTime.UtcNow;
            var currentStartDefault = now.AddMonths(-1);
            var currentEndDefault = now;
            var previousStartDefault = currentStartDefault.AddMonths(-1);
            var previousEndDefault = currentStartDefault.AddDays(-1);

            var currentStartUtc = currentStart.HasValue ? DateTimeHelper.ToUtc(currentStart.Value) : currentStartDefault;
            var currentEndUtc = currentEnd.HasValue ? DateTimeHelper.ToUtc(currentEnd.Value) : currentEndDefault;
            var previousStartUtc = previousStart.HasValue ? DateTimeHelper.ToUtc(previousStart.Value) : previousStartDefault;
            var previousEndUtc = previousEnd.HasValue ? DateTimeHelper.ToUtc(previousEnd.Value) : previousEndDefault;

            // Текущий период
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

            var currentOccupancy = await _context.BedOccupancies
                .Where(bo => !bo.IsDeleted && bo.AdmissionDate >= currentStartUtc && bo.AdmissionDate <= currentEndUtc)
                .CountAsync();

            // Предыдущий период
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

            var previousOccupancy = await _context.BedOccupancies
                .Where(bo => !bo.IsDeleted && bo.AdmissionDate >= previousStartUtc && bo.AdmissionDate <= previousEndUtc)
                .CountAsync();

            // Расчет изменений
            var patientsChange = currentPatients - previousPatients;
            var patientsPercentage = previousPatients > 0 ? (double)patientsChange / previousPatients * 100 : 0;

            var appointmentsChange = currentAppointments - previousAppointments;
            var appointmentsPercentage = previousAppointments > 0 ? (double)appointmentsChange / previousAppointments * 100 : 0;

            var coursesChange = currentCourses - previousCourses;
            var coursesPercentage = previousCourses > 0 ? (double)coursesChange / previousCourses * 100 : 0;

            var revenueChange = (double)(currentRevenue - previousRevenue);
            var revenuePercentage = previousRevenue > 0 ? revenueChange / (double)previousRevenue * 100 : 0;

            var occupancyChange = currentOccupancy - previousOccupancy;
            var occupancyPercentage = previousOccupancy > 0 ? (double)occupancyChange / previousOccupancy * 100 : 0;

            return Ok(new
            {
                CurrentPeriod = new
                {
                    Patients = currentPatients,
                    Appointments = currentAppointments,
                    Courses = currentCourses,
                    Revenue = Math.Round(currentRevenue, 2),
                    BedOccupancy = currentOccupancy
                },
                PreviousPeriod = new
                {
                    Patients = previousPatients,
                    Appointments = previousAppointments,
                    Courses = previousCourses,
                    Revenue = Math.Round(previousRevenue, 2),
                    BedOccupancy = previousOccupancy
                },
                Changes = new
                {
                    Patients = new { Value = patientsChange, Percentage = Math.Round(patientsPercentage, 2) },
                    Appointments = new { Value = appointmentsChange, Percentage = Math.Round(appointmentsPercentage, 2) },
                    Courses = new { Value = coursesChange, Percentage = Math.Round(coursesPercentage, 2) },
                    Revenue = new { Value = Math.Round(revenueChange, 2), Percentage = Math.Round(revenuePercentage, 2) },
                    BedOccupancy = new { Value = occupancyChange, Percentage = Math.Round(occupancyPercentage, 2) }
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении сравнительной аналитики", error = ex.Message });
        }
    }

    /// <summary>
    /// Аналитика по оборудованию
    /// </summary>
    [HttpGet("equipment")]
    public async Task<IActionResult> GetEquipmentAnalytics()
    {
        try
        {
            // Получаем все ресурсы, которые могут быть оборудованием
            var allResources = await _context.Resources
                .Where(r => !r.IsDeleted)
                .ToListAsync();

            // Фильтруем оборудование
            var equipment = allResources
                .Where(r => r.ResourceType == ResourceType.Equipment)
                .ToList();

            // Если оборудование не найдено, проверяем все ресурсы
            if (equipment.Count == 0)
            {
                equipment = allResources.Take(50).ToList(); // Берем все ресурсы как оборудование
            }

            var totalEquipment = equipment.Count;
            var activeEquipment = equipment.Count(e => e.IsActive);

            var utilizationRate = totalEquipment > 0 ? (double)activeEquipment / totalEquipment * 100 : 0;

            var maintenanceDue = equipment.Count(e => e.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance);

            var equipmentByCategory = equipment
                .GroupBy(e => e.ResourceType.ToString())
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count(),
                    UtilizationRate = g.Count() > 0 ? (double)g.Count(ge => ge.IsActive) / g.Count() * 100 : 0
                })
                .ToList();

            var equipmentByStatus = equipment
                .GroupBy(e => e.IsActive ? "Активно" : "Неактивно")
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToList();

            // Maintenance schedule
            var maintenanceSchedule = equipment
                .Where(e => e.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance || 
                          e.AvailabilityStatus == ResourceAvailabilityStatus.Busy)
                .Take(20)
                .Select(e => new
                {
                    EquipmentName = e.Name,
                    NextMaintenanceDate = DateTime.UtcNow.AddDays(30),
                    DaysUntilMaintenance = 30
                })
                .ToList();

            return Ok(new
            {
                TotalEquipment = totalEquipment,
                ActiveEquipment = activeEquipment,
                UtilizationRate = Math.Round(utilizationRate, 2),
                MaintenanceDue = maintenanceDue,
                EquipmentByCategory = equipmentByCategory,
                EquipmentByStatus = equipmentByStatus,
                MaintenanceSchedule = maintenanceSchedule
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении аналитики оборудования", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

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
            
            // Если нет визитов, возвращаем структуру с нулями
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

            // Расчет затрат
            var fuelCost = totalDistanceKm * 15m; // 15 руб/км
            var personnelCost = (decimal)(visits.Where(v => v.ActualDurationMinutes.HasValue)
                .Sum(v => v.ActualDurationMinutes!.Value) / 60.0) * 500m; // 500 руб/час
            var equipmentCost = totalVisits * 200m; // 200 руб/визит на оборудование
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

    /// <summary>
    /// Экспорт аналитики
    /// </summary>
    [HttpGet("export/{type}")]
    public async Task<IActionResult> ExportAnalytics(
        string type,
        [FromQuery] string format = "excel",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            // Получаем данные в зависимости от типа - вызываем внутренние методы
            object? reportData = null;
            switch (type.ToLower())
            {
                case "financial":
                    var financialResult = await GetFinancialAnalyticsInternal(start, end);
                    reportData = financialResult;
                    break;
                case "mobile-rehab":
                    var mobileResult = await GetMobileRehabAnalyticsInternal(start, end);
                    reportData = mobileResult;
                    break;
                case "equipment":
                    var equipmentResult = await GetEquipmentAnalyticsInternal();
                    reportData = equipmentResult;
                    break;
                default:
                    return BadRequest(new { message = "Неизвестный тип отчета" });
            }
            
            if (reportData == null)
                return NotFound(new { message = "Данные не найдены" });

            if (format.ToLower() == "pdf")
            {
                var pdfBytes = await _exportService.ExportToPdfAsync(type, reportData, start, end);
                return File(pdfBytes, "application/pdf", $"analytics-{type}-{DateTime.UtcNow:yyyyMMdd}.pdf");
            }
            else
            {
                var excelBytes = await _exportService.ExportToExcelAsync(type, reportData, start, end);
                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                    $"analytics-{type}-{DateTime.UtcNow:yyyyMMdd}.xlsx");
            }
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при экспорте аналитики", error = ex.Message });
        }
    }

    // Внутренние методы для получения данных (без IActionResult)
    private async Task<object?> GetFinancialAnalyticsInternal(DateTime start, DateTime end)
    {
        try
        {
            // Доходы из счетов
            var invoices = await _context.Invoices
                .Where(i => !i.IsDeleted && i.IssueDate >= start && i.IssueDate <= end)
                .ToListAsync();

            var totalRevenue = invoices.Where(i => i.Status == InvoiceStatus.Paid || 
                                                   i.Status == InvoiceStatus.Issued ||
                                                   i.Status == InvoiceStatus.PartiallyPaid)
                .Sum(i => i.TotalAmount);

            var staffExpenses = await _context.Staff
                .Where(s => !s.IsDeleted && s.IsActive)
                .CountAsync() * 50000;

            var payments = await _context.Payments
                .Where(p => !p.IsDeleted && p.PaymentDate >= start && p.PaymentDate <= end)
                .ToListAsync();

            var totalExpenses = staffExpenses + payments.Sum(p => p.Amount) * 0.3m;
            var netProfit = totalRevenue - totalExpenses;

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

            return new
            {
                TotalRevenue = Math.Round(totalRevenue, 2),
                TotalExpenses = Math.Round(totalExpenses, 2),
                NetProfit = Math.Round(netProfit, 2),
                RevenueByService = revenueByService,
                RevenueByMonth = revenueByMonth,
                OutstandingInvoices = outstandingInvoices,
                AverageInvoiceAmount = Math.Round(averageInvoiceAmount, 2),
                CollectionRate = Math.Round(collectionRate, 2)
            };
        }
        catch
        {
            return null;
        }
    }

    private async Task<object?> GetEquipmentAnalyticsInternal()
    {
        try
        {
            var equipment = await _context.Resources
                .Where(r => !r.IsDeleted && r.ResourceType == ResourceType.Equipment)
                .ToListAsync();

            var totalEquipment = equipment.Count;
            var activeEquipment = equipment.Count(e => e.IsActive);
            var utilizationRate = totalEquipment > 0 ? (double)activeEquipment / totalEquipment * 100 : 0;
            var maintenanceDue = equipment.Count(e => e.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance);

            var equipmentByCategory = equipment
                .GroupBy(e => e.ResourceType.ToString())
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count(),
                    UtilizationRate = g.Count() > 0 ? (double)g.Count(ge => ge.IsActive) / g.Count() * 100 : 0
                })
                .ToList();

            var equipmentByStatus = equipment
                .GroupBy(e => e.IsActive ? "Активно" : "Неактивно")
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToList();

            var maintenanceSchedule = equipment
                .Where(e => e.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance || e.AvailabilityStatus == ResourceAvailabilityStatus.Busy)
                .Take(20)
                .Select(e => new
                {
                    EquipmentName = e.Name,
                    NextMaintenanceDate = DateTime.UtcNow.AddDays(30),
                    DaysUntilMaintenance = 30
                })
                .ToList();

            return new
            {
                TotalEquipment = totalEquipment,
                ActiveEquipment = activeEquipment,
                UtilizationRate = Math.Round(utilizationRate, 2),
                MaintenanceDue = maintenanceDue,
                EquipmentByCategory = equipmentByCategory,
                EquipmentByStatus = equipmentByStatus,
                MaintenanceSchedule = maintenanceSchedule
            };
        }
        catch
        {
            return null;
        }
    }

    private async Task<object?> GetMobileRehabAnalyticsInternal(DateTime start, DateTime end)
    {
        try
        {
            var visits = await _context.MobileVisits
                .Where(v => !v.IsDeleted && v.ScheduledDateTime >= start && v.ScheduledDateTime <= end)
                .Include(v => v.MobileBrigade)
                .ToListAsync();

            var totalVisits = visits.Count;
            var completedVisits = visits.Count(v => v.Status == MobileVisitStatus.Completed);
            var totalDistanceKm = visits.Where(v => v.DistanceKm.HasValue).Sum(v => (decimal)v.DistanceKm!.Value);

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

            return new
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
            };
        }
        catch
        {
            return null;
        }
    }
}

