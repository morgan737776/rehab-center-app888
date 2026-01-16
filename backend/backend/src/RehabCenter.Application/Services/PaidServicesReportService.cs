using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Billing;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class PaidServicesReportService : IPaidServicesReportService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PaidServicesReportService> _logger;

    public PaidServicesReportService(
        RehabCenterDbContext context,
        ILogger<PaidServicesReportService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PaidServicesReportDto> GetPaidServicesReportAsync(
        DateTime startDate,
        DateTime endDate,
        ReportPeriod period,
        List<Guid>? patientIds = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Генерация отчета по платным услугам за период {StartDate} - {EndDate}", startDate, endDate);

        // Получаем все назначения с платными услугами
        var appointmentsQuery = _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Patient)
            .Where(a => !a.IsDeleted &&
                       a.Service != null &&
                       a.Service.IsPaid &&
                       a.ScheduledDateTime >= startDate &&
                       a.ScheduledDateTime <= endDate);

        // Фильтр по пациентам, если указаны
        if (patientIds != null && patientIds.Any())
        {
            appointmentsQuery = appointmentsQuery.Where(a => patientIds.Contains(a.PatientId));
        }

        var appointments = await appointmentsQuery.ToListAsync(cancellationToken);

        // Получаем связанные счета
        var appointmentIds = appointments.Where(a => a.Id != Guid.Empty).Select(a => a.Id).ToList();
        var invoiceItems = await _context.InvoiceItems
            .Include(ii => ii.Invoice)
                .ThenInclude(i => i!.Patient)
            .Include(ii => ii.Service)
            .Where(ii => !ii.IsDeleted &&
                        ii.AppointmentId != null &&
                        appointmentIds.Contains(ii.AppointmentId.Value))
            .ToListAsync(cancellationToken);

        // Общая статистика
        var totalPaidServices = appointments.Count;
        var uniquePatients = appointments
            .Select(a => a.PatientId)
            .Distinct()
            .Count();
        var uniqueServices = appointments
            .Select(a => a.ServiceId)
            .Distinct()
            .Count();

        // Расчет выручки из счетов и назначений
        var totalRevenue = invoiceItems.Sum(ii => ii.LineTotal);
        if (totalRevenue == 0)
        {
            // Если нет счетов, используем цену из услуги
            totalRevenue = appointments
                .Where(a => a.Service != null && a.Service.Price.HasValue)
                .Sum(a => a.Service!.Price!.Value);
        }

        // Статистика по пациентам
        var patientsStats = appointments
            .GroupBy(a => a.PatientId)
            .Select(g => new PatientPaidServicesDto
            {
                PatientId = g.Key,
                PatientName = g.First().Patient?.FullName ?? "Неизвестно",
                ServicesCount = g.Count(),
                TotalAmount = g.Sum(a => a.Service?.Price ?? 0),
                Services = g.Select(a => new ServiceDetailDto
                {
                    ServiceId = a.ServiceId,
                    ServiceName = a.Service?.Name ?? "Неизвестно",
                    AppointmentId = a.Id,
                    ServiceDate = a.ScheduledDateTime,
                    Price = a.Service?.Price ?? 0,
                    InvoiceId = invoiceItems.FirstOrDefault(ii => ii.AppointmentId == a.Id)?.InvoiceId,
                    InvoiceNumber = invoiceItems.FirstOrDefault(ii => ii.AppointmentId == a.Id)?.Invoice?.InvoiceNumber,
                    PaymentStatus = invoiceItems.FirstOrDefault(ii => ii.AppointmentId == a.Id)?.Invoice?.Status.ToString()
                }).ToList()
            })
            .OrderByDescending(p => p.TotalAmount)
            .ToList();

        // Популярность услуг
        var servicePopularity = await GetServicePopularityAsync(startDate, endDate, cancellationToken);

        // Статистика по периодам
        var periodStatistics = CalculatePeriodStatistics(appointments, startDate, endDate, period);

        // Статистика по счетам
        var invoices = await _context.Invoices
            .Include(i => i.Patient)
            .Include(i => i.Items)
            .Where(i => !i.IsDeleted &&
                       i.IssueDate >= startDate &&
                       i.IssueDate <= endDate &&
                       i.Items.Any(ii => ii.Service != null && ii.Service.IsPaid))
            .ToListAsync(cancellationToken);

        var invoiceSummaries = invoices.Select(i => new InvoiceSummaryDto
        {
            InvoiceId = i.Id,
            InvoiceNumber = i.InvoiceNumber,
            PatientId = i.PatientId,
            PatientName = i.Patient.FullName,
            IssueDate = i.IssueDate,
            TotalAmount = i.TotalAmount,
            PaidAmount = i.Payments?.Sum(p => p.Amount) ?? 0,
            Status = i.Status.ToString(),
            PaidServicesCount = i.Items.Count(ii => ii.Service != null && ii.Service.IsPaid)
        }).ToList();

        var totalInvoices = invoices.Count;
        var totalPaidAmount = invoices
            .Where(i => i.Status == InvoiceStatus.Paid || i.Status == InvoiceStatus.PartiallyPaid)
            .Sum(i => i.Payments?.Sum(p => p.Amount) ?? 0);
        var totalPendingAmount = invoices
            .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Draft)
            .Sum(i => i.TotalAmount);

        return new PaidServicesReportDto
        {
            StartDate = startDate,
            EndDate = endDate,
            Period = period,
            TotalPaidServices = totalPaidServices,
            TotalRevenue = totalRevenue,
            UniquePatients = uniquePatients,
            UniqueServices = uniqueServices,
            Patients = patientIds != null && patientIds.Any() ? patientsStats : null,
            ServicePopularity = servicePopularity,
            PeriodStatistics = periodStatistics,
            TotalInvoices = totalInvoices,
            TotalPaidAmount = totalPaidAmount,
            TotalPendingAmount = totalPendingAmount,
            Invoices = invoiceSummaries
        };
    }

    public async Task<PatientPaidServicesDto> GetPatientPaidServicesReportAsync(
        Guid patientId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var appointments = await _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Patient)
            .Where(a => !a.IsDeleted &&
                       a.PatientId == patientId &&
                       a.Service != null &&
                       a.Service.IsPaid &&
                       a.ScheduledDateTime >= start &&
                       a.ScheduledDateTime <= end)
            .ToListAsync(cancellationToken);

        var invoiceItems = await _context.InvoiceItems
            .Include(ii => ii.Invoice)
            .Include(ii => ii.Service)
            .Where(ii => !ii.IsDeleted &&
                        ii.AppointmentId != null &&
                        appointments.Select(a => a.Id).Contains(ii.AppointmentId.Value))
            .ToListAsync(cancellationToken);

        return new PatientPaidServicesDto
        {
            PatientId = patientId,
            PatientName = appointments.FirstOrDefault()?.Patient?.FullName ?? "Неизвестно",
            ServicesCount = appointments.Count,
            TotalAmount = appointments.Sum(a => a.Service?.Price ?? 0),
            Services = appointments.Select(a => new ServiceDetailDto
            {
                ServiceId = a.ServiceId,
                ServiceName = a.Service?.Name ?? "Неизвестно",
                AppointmentId = a.Id,
                ServiceDate = a.ScheduledDateTime,
                Price = a.Service?.Price ?? 0,
                InvoiceId = invoiceItems.FirstOrDefault(ii => ii.AppointmentId == a.Id)?.InvoiceId,
                InvoiceNumber = invoiceItems.FirstOrDefault(ii => ii.AppointmentId == a.Id)?.Invoice?.InvoiceNumber,
                PaymentStatus = invoiceItems.FirstOrDefault(ii => ii.AppointmentId == a.Id)?.Invoice?.Status.ToString()
            }).ToList()
        };
    }

    public async Task<List<ServicePopularityDto>> GetServicePopularityAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        var appointments = await _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Patient)
            .Where(a => !a.IsDeleted &&
                       a.Service != null &&
                       a.Service.IsPaid &&
                       a.ScheduledDateTime >= startDate &&
                       a.ScheduledDateTime <= endDate)
            .ToListAsync(cancellationToken);

        var invoiceItems = await _context.InvoiceItems
            .Include(ii => ii.Service)
            .Include(ii => ii.Invoice)
            .Where(ii => !ii.IsDeleted &&
                        ii.Service != null &&
                        ii.Service.IsPaid &&
                        ii.Invoice != null &&
                        ii.Invoice.IssueDate >= startDate &&
                        ii.Invoice.IssueDate <= endDate)
            .ToListAsync(cancellationToken);

        // Группируем по услугам
        var serviceStats = appointments
            .GroupBy(a => a.ServiceId)
            .Select(g => new
            {
                ServiceId = g.Key,
                Service = g.First().Service!,
                OrderCount = g.Count(),
                PatientCount = g.Select(a => a.PatientId).Distinct().Count(),
                TotalRevenue = invoiceItems
                    .Where(ii => ii.ServiceId == g.Key)
                    .Sum(ii => ii.LineTotal)
            })
            .ToList();

        // Получаем данные за предыдущий период для расчета тренда
        var previousStart = startDate.AddDays(-(endDate - startDate).Days);
        var previousEnd = startDate;
        var previousAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a => !a.IsDeleted &&
                       a.Service != null &&
                       a.Service.IsPaid &&
                       a.ScheduledDateTime >= previousStart &&
                       a.ScheduledDateTime < previousEnd)
            .ToListAsync(cancellationToken);

        var previousServiceStats = previousAppointments
            .GroupBy(a => a.ServiceId)
            .ToDictionary(g => g.Key, g => g.Count());

        var maxOrderCount = serviceStats.Any() ? serviceStats.Max(s => s.OrderCount) : 1;

        var result = serviceStats.Select(s => new ServicePopularityDto
        {
            ServiceId = s.ServiceId,
            ServiceName = s.Service.Name,
            ServiceCode = s.Service.Code,
            OrderCount = s.OrderCount,
            PatientCount = s.PatientCount,
            TotalRevenue = s.TotalRevenue > 0 ? s.TotalRevenue : (s.Service.Price ?? 0) * s.OrderCount,
            AveragePrice = s.Service.Price ?? 0,
            PopularityScore = maxOrderCount > 0 ? (decimal)s.OrderCount / maxOrderCount * 100 : 0,
            DemandTrend = previousServiceStats.TryGetValue(s.ServiceId, out var prevCount) && prevCount > 0
                ? ((decimal)(s.OrderCount - prevCount) / prevCount) * 100
                : s.OrderCount > 0 ? 100 : 0
        })
        .OrderByDescending(s => s.PopularityScore)
        .ToList();

        return result;
    }

    private List<PeriodStatisticsDto> CalculatePeriodStatistics(
        List<Appointment> appointments,
        DateTime startDate,
        DateTime endDate,
        ReportPeriod period)
    {
        var result = new List<PeriodStatisticsDto>();

        switch (period)
        {
            case ReportPeriod.Day:
                var days = Enumerable.Range(0, (endDate - startDate).Days + 1)
                    .Select(i => startDate.AddDays(i))
                    .ToList();
                result = days.Select(day => new PeriodStatisticsDto
                {
                    PeriodStart = day.Date,
                    PeriodEnd = day.Date.AddDays(1).AddTicks(-1),
                    PeriodLabel = day.ToString("dd.MM.yyyy"),
                    ServicesCount = appointments.Count(a => a.ScheduledDateTime.Date == day.Date),
                    Revenue = appointments
                        .Where(a => a.ScheduledDateTime.Date == day.Date && a.Service != null && a.Service.Price.HasValue)
                        .Sum(a => a.Service!.Price!.Value),
                    PatientsCount = appointments
                        .Where(a => a.ScheduledDateTime.Date == day.Date)
                        .Select(a => a.PatientId)
                        .Distinct()
                        .Count()
                }).ToList();
                break;

            case ReportPeriod.Week:
                var weeks = new List<(DateTime Start, DateTime End)>();
                var current = startDate;
                while (current <= endDate)
                {
                    var weekStart = current.Date.AddDays(-(int)current.DayOfWeek);
                    var weekEnd = weekStart.AddDays(7).AddTicks(-1);
                    if (weekEnd > endDate) weekEnd = endDate;
                    weeks.Add((weekStart, weekEnd));
                    current = weekEnd.AddDays(1);
                }
                result = weeks.Select(w => new PeriodStatisticsDto
                {
                    PeriodStart = w.Start,
                    PeriodEnd = w.End,
                    PeriodLabel = $"Неделя {w.Start:dd.MM} - {w.End:dd.MM.yyyy}",
                    ServicesCount = appointments.Count(a => a.ScheduledDateTime >= w.Start && a.ScheduledDateTime <= w.End),
                    Revenue = appointments
                        .Where(a => a.ScheduledDateTime >= w.Start && a.ScheduledDateTime <= w.End && a.Service != null && a.Service.Price.HasValue)
                        .Sum(a => a.Service!.Price!.Value),
                    PatientsCount = appointments
                        .Where(a => a.ScheduledDateTime >= w.Start && a.ScheduledDateTime <= w.End)
                        .Select(a => a.PatientId)
                        .Distinct()
                        .Count()
                }).ToList();
                break;

            case ReportPeriod.Month:
                var months = new List<(DateTime Start, DateTime End)>();
                var currentMonth = startDate;
                while (currentMonth <= endDate)
                {
                    var monthStart = new DateTime(currentMonth.Year, currentMonth.Month, 1);
                    var monthEnd = monthStart.AddMonths(1).AddTicks(-1);
                    if (monthEnd > endDate) monthEnd = endDate;
                    months.Add((monthStart, monthEnd));
                    currentMonth = monthEnd.AddDays(1);
                }
                result = months.Select(m => new PeriodStatisticsDto
                {
                    PeriodStart = m.Start,
                    PeriodEnd = m.End,
                    PeriodLabel = m.Start.ToString("MMMM yyyy", new System.Globalization.CultureInfo("ru-RU")),
                    ServicesCount = appointments.Count(a => a.ScheduledDateTime >= m.Start && a.ScheduledDateTime <= m.End),
                    Revenue = appointments
                        .Where(a => a.ScheduledDateTime >= m.Start && a.ScheduledDateTime <= m.End && a.Service != null && a.Service.Price.HasValue)
                        .Sum(a => a.Service!.Price!.Value),
                    PatientsCount = appointments
                        .Where(a => a.ScheduledDateTime >= m.Start && a.ScheduledDateTime <= m.End)
                        .Select(a => a.PatientId)
                        .Distinct()
                        .Count()
                }).ToList();
                break;
        }

        return result;
    }
}

