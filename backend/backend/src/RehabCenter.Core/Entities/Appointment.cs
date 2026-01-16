using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Назначение/Процедура (поддержка всех трех форм реабилитации)
/// </summary>
public class Appointment : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    // Связь с услугой из программы реабилитации (для автоматизации)
    public Guid? RehabProgramServiceId { get; set; }
    public RehabProgramService? RehabProgramService { get; set; }
    
    // Для обратной совместимости (старое поле)
    public Guid? RehabilitationCourseId { get; set; }
    
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    // Для обратной совместимости (основной ресурс)
    public Guid? ResourceId { get; set; }
    public Resource? Resource { get; set; }
    
    // Кабинет для назначения
    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }
    
    // Множественные ресурсы (many-to-many)
    public ICollection<AppointmentResource> AppointmentResources { get; set; } = new List<AppointmentResource>();
    
    // Множественные сотрудники (many-to-many) - для групповых занятий, комиссий
    public ICollection<AppointmentStaff> AppointmentStaff { get; set; } = new List<AppointmentStaff>();
    
    // Тип формы реабилитации
    public RehabFormType FormType { get; set; }
    
    // Дата и время
    public DateTime ScheduledDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime? ActualStartTime { get; set; }
    public DateTime? ActualEndTime { get; set; }
    
    // Статус
    public AppointmentStatus Status { get; set; }
    
    // Для мобильных бригад
    public Guid? MobileBrigadeId { get; set; }
    public MobileBrigade? MobileBrigade { get; set; }
    public string? LocationAddress { get; set; }
    public double? LocationLatitude { get; set; }
    public double? LocationLongitude { get; set; }
    
    // Заметки
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    
    // Журнал процедуры
    public ProcedureLog? ProcedureLog { get; set; }
    
    // Заключения специалистов
    public ICollection<ProcedureConclusion> Conclusions { get; set; } = new List<ProcedureConclusion>();
    
    // Повторяющиеся назначения (RRULE)
    public string? RecurrenceRule { get; set; } // RRULE строка (например: "FREQ=WEEKLY;BYDAY=MO,WE,FR")
    public DateTime? RecurrenceEndDate { get; set; } // Дата окончания повторений
    public int? RecurrenceCount { get; set; } // Количество повторений (альтернатива RecurrenceEndDate)
    public Guid? ParentAppointmentId { get; set; } // Связь с родительским назначением (для серии)
    public Appointment? ParentAppointment { get; set; } // Навигационное свойство
    public ICollection<Appointment> ChildAppointments { get; set; } = new List<Appointment>(); // Дочерние назначения в серии
    
    // Optimistic Concurrency: версия строки для предотвращения конфликтов
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
