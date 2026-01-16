using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Запись на комиссию (ОК или ВК)
/// </summary>
public class CommitteeAppointment : BaseEntity
{
    // Тип комиссии
    public CommitteeType CommitteeType { get; set; }
    
    // Комиссия (1, 2, 3)
    public CommitteeFloor Floor { get; set; }
    
    // Дата и время
    public DateTime ScheduledDateTime { get; set; }
    public DateTime? ActualStartDateTime { get; set; }
    public DateTime? ActualEndDateTime { get; set; }
    
    // Статус записи
    public CommitteeAppointmentStatus Status { get; set; } = CommitteeAppointmentStatus.Scheduled;
    
    // Связь с обращением (звонком)
    public Guid CallRecordId { get; set; }
    public CallRecord CallRecord { get; set; } = null!;
    
    // Связь с пациентом (если ЭМК создана)
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    // Члены комиссии
    public ICollection<CommitteeMember> CommitteeMembers { get; set; } = new List<CommitteeMember>();
    
    // Результат комиссии
    public bool? IsPassed { get; set; } // null - не проведено, true - прошёл, false - отклонён
    public string? ResultNotes { get; set; }
    public DateTime? ResultDate { get; set; }
    
    // Примечание: документы хранятся в Document с CommitteeAppointmentId
    
    // Лист ожидания (если была перезапись из листа ожидания)
    public Guid? WaitingListEntryId { get; set; }
    public WaitingListEntry? WaitingListEntry { get; set; }
}

/// <summary>
/// Член комиссии (участник)
/// </summary>
public class CommitteeMember : BaseEntity
{
    public Guid CommitteeAppointmentId { get; set; }
    public CommitteeAppointment CommitteeAppointment { get; set; } = null!;
    
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    public string Role { get; set; } = string.Empty; // Председатель, Член, Секретарь
    public bool IsPresent { get; set; } = false;
    public string? Notes { get; set; }
}
