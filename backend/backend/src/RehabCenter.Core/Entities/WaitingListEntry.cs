using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Запись в листе ожидания
/// </summary>
public class WaitingListEntry : BaseEntity
{
    // Тип комиссии, на которую ожидается запись
    public CommitteeType CommitteeType { get; set; }
    
    // Комиссия (1, 2, 3)
    public CommitteeFloor Floor { get; set; }
    
    // Приоритет
    public WaitingListPriority Priority { get; set; } = WaitingListPriority.Normal;
    
    // Связь с обращением
    public Guid CallRecordId { get; set; }
    public CallRecord CallRecord { get; set; } = null!;
    
    // Связь с пациентом (если есть)
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    // Дата добавления в лист ожидания
    public DateTime AddedDate { get; set; } = DateTime.UtcNow;
    
    // Предпочтительные даты/время (опционально)
    public DateTime? PreferredDate { get; set; }
    public string? PreferredTimeRange { get; set; } // JSON или текст
    
    // Запись на комиссию (если была перезапись)
    public Guid? CommitteeAppointmentId { get; set; }
    public CommitteeAppointment? CommitteeAppointment { get; set; }
    
    // Статус
    public bool IsActive { get; set; } = true;
    public DateTime? AssignedDate { get; set; } // Дата назначения
    
    // Примечания
    public string? Notes { get; set; }
}





