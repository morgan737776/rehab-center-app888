namespace RehabCenter.Core.Entities.Clinical;

using RehabCenter.Core.Entities;

/// <summary>
/// Лекарственный препарат пациента
/// </summary>
public class Medication : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Dosage { get; set; }
    public string? Frequency { get; set; } // "2 раза в день", "каждые 6 часов"
    public string? Route { get; set; } // "перорально", "внутримышечно", "внутривенно"
    
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    
    public string? PrescribedBy { get; set; } // Имя врача
    public Guid? PrescribedByStaffId { get; set; }
    public Staff? PrescribedByStaff { get; set; }
    
    // Связь с клиническим назначением (для отслеживания)
    public Guid? ClinicalOrderId { get; set; }
    public Clinical.ClinicalOrder? ClinicalOrder { get; set; }
    
    // Связь с назначением/приемом (для контекста)
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    // Связь с препаратом из справочника (для проверки взаимодействий)
    public Guid? DrugId { get; set; }
    public Drug? Drug { get; set; }
    
    public string? Notes { get; set; }
    public string? Indication { get; set; } // Показание для применения
    
    // Взаимодействия с другими лекарствами
    public string? Interactions { get; set; } // JSON или текст о взаимодействиях
    
    // Режим приёма
    public bool BeforeMeal { get; set; }
    public bool AfterMeal { get; set; }
    public bool WithFood { get; set; }
}




