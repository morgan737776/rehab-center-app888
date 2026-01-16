namespace RehabCenter.Core.Entities;

/// <summary>
/// Выезд/визит мобильной бригады к пациенту
/// </summary>
public class MobileVisit : BaseEntity
{
    public Guid MobileBrigadeId { get; set; }
    public MobileBrigade MobileBrigade { get; set; } = null!;
    
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    // Связь с курсом реабилитации (если визит в рамках курса)
    public Guid? RehabilitationCourseId { get; set; }
    public RehabilitationCourse? RehabilitationCourse { get; set; }
    
    // Планирование
    public DateTime ScheduledDateTime { get; set; }
    public DateTime? ActualStartTime { get; set; }
    public DateTime? ActualEndTime { get; set; }
    
    // Локация
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    
    // Статус визита
    public MobileVisitStatus Status { get; set; }
    
    // GPS трекинг
    public string? RouteJson { get; set; } // JSON с точками маршрута
    public double? DistanceKm { get; set; } // Пройденное расстояние
    public int? EstimatedDurationMinutes { get; set; } // Расчетное время в пути
    public int? ActualDurationMinutes { get; set; } // Фактическое время в пути
    
    // Отчет о визите
    public VisitReport? VisitReport { get; set; }
    
    // Услуги, оказанные во время визита
    public ICollection<VisitService> VisitServices { get; set; } = new List<VisitService>();
    
    // Заметки
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
}

public enum MobileVisitStatus
{
    Scheduled,      // Запланирован
    InRoute,        // В пути
    Arrived,        // Прибыл
    InProgress,     // В процессе
    Completed,      // Завершен
    Cancelled,      // Отменен
    NoShow          // Пациент не принял
}

