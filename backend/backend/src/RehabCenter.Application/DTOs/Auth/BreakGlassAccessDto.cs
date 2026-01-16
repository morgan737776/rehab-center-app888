namespace RehabCenter.Application.DTOs.Auth;

/// <summary>
/// DTO для запроса экстренного доступа
/// </summary>
public class BreakGlassAccessRequestDto
{
    /// <summary>
    /// ID ресурса, к которому требуется доступ (например, PatientId, DocumentId, EncounterId)
    /// </summary>
    public Guid ResourceId { get; set; }

    /// <summary>
    /// Тип ресурса (Patient, Document, Encounter и т.д.)
    /// </summary>
    public string ResourceType { get; set; } = string.Empty;

    /// <summary>
    /// Причина доступа (обязательное поле, минимум 10 символов)
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Длительность доступа в минутах (по умолчанию 30 минут, максимум 480 минут / 8 часов)
    /// </summary>
    public int? DurationMinutes { get; set; } = 30;
}

/// <summary>
/// Результат запроса экстренного доступа
/// </summary>
public class BreakGlassAccessResultDto
{
    public Guid AccessId { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
}

/// <summary>
/// Результат проверки экстренного доступа
/// </summary>
public class BreakGlassAccessCheckResult
{
    public bool IsActive { get; set; }
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
}

