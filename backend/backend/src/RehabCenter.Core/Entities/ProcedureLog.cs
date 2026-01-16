namespace RehabCenter.Core.Entities;

/// <summary>
/// Журнал выполнения процедуры
/// </summary>
public class ProcedureLog : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    
    // Фактические данные выполнения
    public DateTime CompletedDateTime { get; set; }
    public int ActualDurationMinutes { get; set; }
    
    // Результаты и наблюдения
    public string? Observations { get; set; }
    public string? PatientResponse { get; set; }
    
    // Метрики сеанса (если применимо)
    public string? SessionMetricsJson { get; set; }
    
    // Рекомендации
    public string? Recommendations { get; set; }
    
    // Следующие действия
    public string? NextActions { get; set; }
    
    // Подпись выполнившего
    public Guid CompletedByStaffId { get; set; }
    public Staff CompletedByStaff { get; set; } = null!;
    
    // Для мобильных бригад - фото отчеты
    public ICollection<Document> Documents { get; set; } = new List<Document>();
}


