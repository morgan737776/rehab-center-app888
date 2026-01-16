using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс для работы с API ЕГИСЗ (Единая государственная информационная система здравоохранения)
/// </summary>
public interface IEGISZService
{
    /// <summary>
    /// Получить данные пациента из ЕГИСЗ по идентификатору ЭМК
    /// </summary>
    Task<EGISZPatientData?> GetPatientDataAsync(string externalEMKId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить список диагнозов пациента из ЕГИСЗ
    /// </summary>
    Task<List<EGISZDiagnosis>> GetPatientDiagnosesAsync(string externalEMKId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить список назначенных лекарств пациента из ЕГИСЗ
    /// </summary>
    Task<List<EGISZMedication>> GetPatientMedicationsAsync(string externalEMKId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить согласие пациента на обработку персональных данных
    /// </summary>
    Task<bool> CheckPatientConsentAsync(string externalEMKId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Синхронизировать диагнозы пациента с ЕГИСЗ
    /// </summary>
    Task SyncDiagnosesAsync(Guid patientId, string externalEMKId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Синхронизировать лекарства пациента с ЕГИСЗ
    /// </summary>
    Task SyncMedicationsAsync(Guid patientId, string externalEMKId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Данные пациента из ЕГИСЗ
/// </summary>
public class EGISZPatientData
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
    public decimal? Height { get; set; }
    public decimal? Weight { get; set; }
    public bool HasConsent { get; set; }
}

/// <summary>
/// Диагноз из ЕГИСЗ
/// </summary>
public class EGISZDiagnosis
{
    public string ICD10Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DiagnosisDate { get; set; }
    public string? DoctorName { get; set; }
    public string? MedicalOrganization { get; set; }
    public bool IsPrimary { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// Лекарство из ЕГИСЗ
/// </summary>
public class EGISZMedication
{
    public string MedicationName { get; set; } = string.Empty;
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Route { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? PrescribingDoctor { get; set; }
    public string? MedicalOrganization { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
}





