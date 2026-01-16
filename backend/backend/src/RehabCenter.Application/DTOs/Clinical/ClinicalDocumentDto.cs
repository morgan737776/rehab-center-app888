using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для клинического документа
/// </summary>
public class ClinicalDocumentDto
{
    public Guid Id { get; set; }
    public Guid EncounterId { get; set; }
    public Guid? PatientId { get; set; }
    public string? PatientName { get; set; }
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public ClinicalDocumentType DocumentType { get; set; }
    
    // Ключевые поля (вынесены из JSONB)
    public string? PrimaryDiagnosisICD10 { get; set; }
    public string? PrimaryDiagnosisDescription { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public decimal? Temperature { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
    public DateTime ExaminationDate { get; set; }
    
    // JSONB данные
    public string StructuredData { get; set; } = "{}";
    public string? TextContent { get; set; }
    
    // Статус подписания
    public bool IsSigned { get; set; }
    public DateTime? SignedAt { get; set; }
    public Guid? SignedByStaffId { get; set; }
    
    // Версионирование
    public int VersionNumber { get; set; }
    public bool IsCurrentVersion { get; set; }
    
    public DateTime CreatedAt { get; set; }

    // Предупреждения от системы контроля качества (Clinical Rules)
    public List<ClinicalRuleWarningDto>? Warnings { get; set; }
}

/// <summary>
/// DTO для создания клинического документа
/// </summary>
public class CreateClinicalDocumentDto
{
    public Guid EncounterId { get; set; }
    public Guid StaffId { get; set; }
    public string Title { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public ClinicalDocumentType DocumentType { get; set; }
    public DateTime ExaminationDate { get; set; }
    public string StructuredData { get; set; } = "{}";
    public string? TextContent { get; set; }
}

/// <summary>
/// DTO для обновления клинического документа
/// </summary>
public class UpdateClinicalDocumentDto
{
    public string? Title { get; set; }
    public string? StructuredData { get; set; }
    public string? TextContent { get; set; }
    public DateTime? ExaminationDate { get; set; }
}

/// <summary>
/// DTO для подписания документа
/// </summary>
public class SignClinicalDocumentDto
{
    public Guid DocumentId { get; set; }
    public Guid SignedByStaffId { get; set; }
    public string? DigitalSignature { get; set; }
}

