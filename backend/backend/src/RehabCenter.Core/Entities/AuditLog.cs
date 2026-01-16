namespace RehabCenter.Core.Entities;

public class AuditLog : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public DateTime Timestamp { get; set; }
    public string? IpAddress { get; set; }
    public string? ChangesJson { get; set; }
    
    /// <summary>
    /// Correlation ID для связи с логами frontend/backend
    /// Позволяет отслеживать запрос от начала до конца
    /// </summary>
    public string? CorrelationId { get; set; }
}


