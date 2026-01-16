namespace RehabCenter.Core.Entities;

/// <summary>
/// Запись в истории болезни (хронологическая лента)
/// </summary>
public class MedicalHistoryEntry : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public string EntryType { get; set; } = string.Empty; 
    // "diagnosis", "appointment", "procedure", "medication", "lab_result", 
    // "hospitalization", "discharge", "progress_note", "observation", "file_upload"

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    public DateTime EntryDate { get; set; }
    
    // Связи с другими сущностями
    public Guid? RelatedDiagnosisId { get; set; }
    public Diagnosis? RelatedDiagnosis { get; set; }
    
    public Guid? RelatedAppointmentId { get; set; }
    public Appointment? RelatedAppointment { get; set; }
    
    public Guid? RelatedCourseId { get; set; }
    public RehabilitationCourse? RelatedCourse { get; set; }
    
    public Guid? RelatedDocumentId { get; set; }
    public Document? RelatedDocument { get; set; }
    
    // Автор записи
    public Guid? CreatedByStaffId { get; set; }
    public Staff? CreatedByStaff { get; set; }
    
    public string? Category { get; set; } // Для группировки
    public string? Tags { get; set; } // JSON массив тегов
    
    // Медицинские показатели (JSON)
    public string? VitalSignsJson { get; set; } // Температура, давление, пульс и т.д.
}


