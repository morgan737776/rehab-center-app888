using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Социальная заявка на ТСР (Технические средства реабилитации) или услуги
/// Может создаваться автоматически при выявлении барьеров (МКФ категория "e")
/// </summary>
public class SocialRequest : BaseEntity
{
    // Связь с пациентом
    [Required]
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    // Связь с целью реабилитации (если создана автоматически)
    public Guid? RehabGoalId { get; set; }
    public RehabGoal? RehabGoal { get; set; }
    
    // Связь со случаем обслуживания (контекст)
    public Guid? EncounterId { get; set; }
    public Clinical.Encounter? Encounter { get; set; }
    
    // Врач, создавший заявку
    [Required]
    public Guid CreatedByStaffId { get; set; }
    public Staff CreatedByStaff { get; set; } = null!;
    
    // Тип заявки
    [Required]
    public SocialRequestType RequestType { get; set; }
    
    // Приоритет
    [Required]
    public RequestPriority Priority { get; set; } = RequestPriority.Medium;
    
    // Статус
    [Required]
    public RequestStatus Status { get; set; } = RequestStatus.Draft;
    
    // Описание и обоснование
    [MaxLength(2000)]
    public string? Description { get; set; }
    
    [MaxLength(2000)]
    public string? Justification { get; set; } // Обоснование заявки
    
    [MaxLength(1000)]
    public string? Notes { get; set; }
    
    // Даты
    public DateTime? SubmittedAt { get; set; }
    
    public DateTime? ApprovedAt { get; set; }
    
    public Guid? ApprovedByStaffId { get; set; }
    public Staff? ApprovedByStaff { get; set; }
}



