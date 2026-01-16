namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для эпизода реабилитации
/// </summary>
public class RehabCycleDto
{
    public Guid Id { get; set; }
    public Guid RehabilitationCourseId { get; set; }
    public Guid PatientId { get; set; }
    public string? PatientName { get; set; }
    public Guid? EncounterId { get; set; }
    
    // ШРМ
    public int? ShrmScore { get; set; }
    public DateTime? ShrmAssessmentDate { get; set; }
    public Guid? ShrmAssessedByStaffId { get; set; }
    public string? ShrmAssessedByStaffName { get; set; }
    
    // МКФ профиль
    public string? IcfProfile { get; set; } // JSON string
    public DateTime? IcfProfileDate { get; set; }
    public Guid? IcfProfileCreatedByStaffId { get; set; }
    public string? IcfProfileCreatedByStaffName { get; set; }
    
    // Период
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    
    // Статус
    public Core.Enums.RehabCycleStatus Status { get; set; }
    
    // Примечания
    public string? Notes { get; set; }
    
    // Связь с планом
    public Guid? RehabPlanId { get; set; }
    
    // МДБ встречи
    public List<MdtMeetingDto> MdtMeetings { get; set; } = new();
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

