namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для экспорта данных в различные форматы
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Экспорт пациентов в Excel
    /// </summary>
    Task<byte[]> ExportPatientsToExcelAsync(List<Guid>? patientIds = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт пациентов в CSV
    /// </summary>
    Task<byte[]> ExportPatientsToCsvAsync(List<Guid>? patientIds = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт расписания в iCal
    /// </summary>
    Task<byte[]> ExportScheduleToICalAsync(DateTime startDate, DateTime endDate, Guid? staffId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт статистики в PDF
    /// </summary>
    Task<byte[]> ExportStatisticsToPdfAsync(Dictionary<string, object> statistics, CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт ЭМК в HL7 FHIR
    /// </summary>
    Task<string> ExportEMKToFHIRAsync(Guid patientId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт данных социального мониторинга
    /// </summary>
    Task<byte[]> ExportSocialMonitoringToExcelAsync(DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
}





