namespace RehabCenter.Core.Entities;

public class Document : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    
    public int Version { get; set; } = 1;
    public Guid? PreviousVersionId { get; set; }
    public Document? PreviousVersion { get; set; }
    
    public string Category { get; set; } = string.Empty;
    public string? Tags { get; set; }
    public string? Description { get; set; }
    
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    public Guid? ProcedureLogId { get; set; }
    public ProcedureLog? ProcedureLog { get; set; }
    
    public Guid? StaffId { get; set; }
    public Staff? Staff { get; set; }
    
    // Социальный мониторинг
    public Guid? CommitteeAppointmentId { get; set; }
    public CommitteeAppointment? CommitteeAppointment { get; set; }
    
    // Заключения по процедурам
    public Guid? ProcedureConclusionId { get; set; }
    public ProcedureConclusion? ProcedureConclusion { get; set; }
    
    public string? AccessLevel { get; set; }
    public Guid UploadedByUserId { get; set; }
}


