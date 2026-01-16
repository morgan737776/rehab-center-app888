using RehabCenter.Application.DTOs.Billing;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для генерации отчетов по платным услугам
/// </summary>
public interface IPaidServicesReportService
{
    /// <summary>
    /// Получить отчет по платным услугам
    /// </summary>
    Task<PaidServicesReportDto> GetPaidServicesReportAsync(
        DateTime startDate,
        DateTime endDate,
        ReportPeriod period,
        List<Guid>? patientIds = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить отчет по платным услугам для конкретного пациента
    /// </summary>
    Task<PatientPaidServicesDto> GetPatientPaidServicesReportAsync(
        Guid patientId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить аналитику популярности и востребованности платных услуг
    /// </summary>
    Task<List<ServicePopularityDto>> GetServicePopularityAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default);
}

