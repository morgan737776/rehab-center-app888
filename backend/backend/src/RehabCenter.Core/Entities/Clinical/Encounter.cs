using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Случай обслуживания (Encounter) - центральная сущность ЕМИАС
/// Отражает любое взаимодействие пациента с медицинской системой
/// </summary>
public class Encounter : BaseEntity
{
    // Связь с пациентом
    [Required]
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    // Врач, ведущий случай
    public Guid? StaffId { get; set; }
    public Staff? Staff { get; set; }
    
    // Время начала и окончания
    [Required]
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    
    // Тип случая обслуживания
    [Required]
    public EncounterType Type { get; set; }
    
    // Статус
    [Required]
    public EncounterStatus Status { get; set; } = EncounterStatus.Scheduled;
    
    // Класс случая (для отчетности)
    public EncounterClass Class { get; set; } = EncounterClass.Ambulatory;
    
    // Связь с расписанием (если есть)
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    // Связь со стационаром (если госпитализация)
    public Guid? BedOccupancyId { get; set; }
    public BedOccupancy? BedOccupancy { get; set; }
    
    // Причина обращения
    [MaxLength(500)]
    public string? ChiefComplaint { get; set; }
    
    // Навигационные свойства
    public ICollection<ClinicalDocument> Documents { get; set; } = new List<ClinicalDocument>();
    public ICollection<ClinicalOrder> Orders { get; set; } = new List<ClinicalOrder>();
    public ICollection<EncounterDiagnosis> Diagnoses { get; set; } = new List<EncounterDiagnosis>();
    
    // Аудит и версионирование
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    
    // Вычисляемые свойства
    public TimeSpan? Duration => EndTime.HasValue 
        ? EndTime.Value - StartTime 
        : DateTime.UtcNow - StartTime;
    
    public bool IsActive => Status == EncounterStatus.InProgress;
}

