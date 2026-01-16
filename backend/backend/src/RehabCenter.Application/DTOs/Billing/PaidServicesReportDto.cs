namespace RehabCenter.Application.DTOs.Billing;

/// <summary>
/// Отчет по платным услугам
/// </summary>
public class PaidServicesReportDto
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public ReportPeriod Period { get; set; }
    
    // Общая статистика
    public int TotalPaidServices { get; set; }
    public decimal TotalRevenue { get; set; }
    public int UniquePatients { get; set; }
    public int UniqueServices { get; set; }
    
    // Статистика по пациентам (если указаны)
    public List<PatientPaidServicesDto>? Patients { get; set; }
    
    // Статистика по услугам (популярность и востребованность)
    public List<ServicePopularityDto> ServicePopularity { get; set; } = new();
    
    // Статистика по периодам (день/неделя/месяц)
    public List<PeriodStatisticsDto> PeriodStatistics { get; set; } = new();
    
    // Связь с биллингом
    public int TotalInvoices { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal TotalPendingAmount { get; set; }
    public List<InvoiceSummaryDto> Invoices { get; set; } = new();
}

public enum ReportPeriod
{
    Day = 1,
    Week = 2,
    Month = 3,
    Custom = 4
}

/// <summary>
/// Статистика по платным услугам для пациента
/// </summary>
public class PatientPaidServicesDto
{
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int ServicesCount { get; set; }
    public decimal TotalAmount { get; set; }
    public List<ServiceDetailDto> Services { get; set; } = new();
}

/// <summary>
/// Популярность и востребованность услуги
/// </summary>
public class ServicePopularityDto
{
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ServiceCode { get; set; } = string.Empty;
    public int OrderCount { get; set; } // Количество заказов
    public int PatientCount { get; set; } // Количество уникальных пациентов
    public decimal TotalRevenue { get; set; }
    public decimal AveragePrice { get; set; }
    public decimal PopularityScore { get; set; } // Оценка популярности (0-100)
    public decimal DemandTrend { get; set; } // Тренд востребованности (% изменения)
}

/// <summary>
/// Статистика по периоду
/// </summary>
public class PeriodStatisticsDto
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public string PeriodLabel { get; set; } = string.Empty;
    public int ServicesCount { get; set; }
    public decimal Revenue { get; set; }
    public int PatientsCount { get; set; }
}

/// <summary>
/// Детали услуги
/// </summary>
public class ServiceDetailDto
{
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public DateTime ServiceDate { get; set; }
    public decimal Price { get; set; }
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? PaymentStatus { get; set; }
}

/// <summary>
/// Сводка по счетам
/// </summary>
public class InvoiceSummaryDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public int PaidServicesCount { get; set; }
}

