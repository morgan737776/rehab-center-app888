namespace RehabCenter.API.DTOs.SignalR;

/// <summary>
/// DTO для delta-обновления назначения через SignalR
/// Передает только измененные поля вместо полного объекта
/// </summary>
public class AppointmentDeltaDto
{
    public Guid AppointmentId { get; set; }
    
    /// <summary>
    /// Измененные поля (только те, что действительно изменились)
    /// </summary>
    public Dictionary<string, object> Changes { get; set; } = new();
    
    public DateTime Timestamp { get; set; }
}

