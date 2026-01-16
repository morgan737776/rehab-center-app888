using RehabCenter.Core.Entities;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для синхронизации с внешней системой ЭМК (ЕГИСЗ)
/// </summary>
public interface IEMKService
{
    /// <summary>
    /// Синхронизировать пациента из внешней ЭМК
    /// </summary>
    Task<Patient?> SyncPatientFromEMKAsync(string externalEMKId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить список пациентов из ЭМК с поиском
    /// </summary>
    Task<List<PatientSearchResult>> SearchPatientsInEMKAsync(string searchTerm, CancellationToken cancellationToken = default);

    /// <summary>
    /// Синхронизировать данные визита обратно в ЭМК
    /// </summary>
    Task<bool> SyncVisitToEMKAsync(Guid visitId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Синхронизировать отчет о визите в ЭМК
    /// </summary>
    Task<bool> SyncVisitReportToEMKAsync(Guid reportId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить полные данные пациента из ЭМК
    /// </summary>
    Task<EMKPatientData?> GetPatientDataFromEMKAsync(string externalEMKId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат поиска пациента в ЭМК
/// </summary>
public class PatientSearchResult
{
    public string ExternalEMKId { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public string? SNILS { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsSynced { get; set; } // Уже синхронизирован в нашей БД
    public Guid? LocalPatientId { get; set; } // ID в нашей БД, если синхронизирован
}

/// <summary>
/// Полные данные пациента из ЭМК
/// </summary>
public class EMKPatientData
{
    public string ExternalEMKId { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? SNILS { get; set; }
    public string? MedicalPolicy { get; set; }
    public string? PassportSeries { get; set; }
    public string? PassportNumber { get; set; }
    public string? Address { get; set; }
    public double? AddressLatitude { get; set; }
    public double? AddressLongitude { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? MedicalHistory { get; set; }
    public string? Allergies { get; set; }
    public string? Contraindications { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? CurrentMedications { get; set; }
    public string? BloodType { get; set; }
    public double? Height { get; set; }
    public double? Weight { get; set; }
    public List<EMKDiagnosis> Diagnoses { get; set; } = new();
    public List<EMKMedication> Medications { get; set; } = new();
}

public class EMKDiagnosis
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime? Date { get; set; }
    public string? Description { get; set; }
}

public class EMKMedication
{
    public string Name { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}






