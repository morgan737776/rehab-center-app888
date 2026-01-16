using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для создания социальной заявки
/// </summary>
public class CreateSocialRequestDto
{
    /// <summary>
    /// ID пациента (обязательно)
    /// </summary>
    [Required]
    public Guid PatientId { get; set; }
    
    /// <summary>
    /// ID цели реабилитации (если создана автоматически)
    /// </summary>
    public Guid? RehabGoalId { get; set; }
    
    /// <summary>
    /// ID случая обслуживания
    /// </summary>
    public Guid? EncounterId { get; set; }
    
    /// <summary>
    /// Тип заявки
    /// </summary>
    [Required]
    public Core.Enums.SocialRequestType RequestType { get; set; }
    
    /// <summary>
    /// Приоритет
    /// </summary>
    [Required]
    public Core.Enums.RequestPriority Priority { get; set; } = Core.Enums.RequestPriority.Medium;
    
    /// <summary>
    /// Описание
    /// </summary>
    [MaxLength(2000)]
    public string? Description { get; set; }
    
    /// <summary>
    /// Обоснование заявки
    /// </summary>
    [MaxLength(2000)]
    public string? Justification { get; set; }
    
    /// <summary>
    /// Заметки
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }
}



