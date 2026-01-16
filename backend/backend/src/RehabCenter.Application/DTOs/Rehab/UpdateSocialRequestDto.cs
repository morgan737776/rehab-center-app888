using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для обновления социальной заявки
/// </summary>
public class UpdateSocialRequestDto
{
    /// <summary>
    /// Тип заявки
    /// </summary>
    public Core.Enums.SocialRequestType? RequestType { get; set; }
    
    /// <summary>
    /// Приоритет
    /// </summary>
    public Core.Enums.RequestPriority? Priority { get; set; }
    
    /// <summary>
    /// Статус
    /// </summary>
    public Core.Enums.RequestStatus? Status { get; set; }
    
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



