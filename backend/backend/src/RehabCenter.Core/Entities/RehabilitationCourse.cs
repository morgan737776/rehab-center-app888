using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Курс реабилитации
/// </summary>
public class RehabilitationCourse : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public Guid? RehabProgramId { get; set; }
    public RehabProgram? RehabProgram { get; set; }
    
    // Тип курса
    public RehabFormType FormType { get; set; }
    
    // Даты
    public DateTime StartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public DateTime? EndDate { get; set; }
    
    // Статус
    public CourseStatus Status { get; set; }
    
    // Медицинские данные
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? Goals { get; set; }
    
    // Результаты
    public string? OutcomeNotes { get; set; }
    public string? Recommendations { get; set; }
    
    // Для мобильных бригад - назначенная бригада
    public Guid? AssignedMobileBrigadeId { get; set; }
    public MobileBrigade? AssignedMobileBrigade { get; set; }
    
    // Мобильные визиты, связанные с курсом
    public ICollection<MobileVisit> MobileVisits { get; set; } = new List<MobileVisit>();
    
    // Навигационные свойства
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<ProgressMetric> ProgressMetrics { get; set; } = new List<ProgressMetric>();
}


