using RehabCenter.Core.Enums;
using RehabCenter.Core.Events.Rehabilitation;

namespace RehabCenter.Core.Entities.Rehabilitation;

/// <summary>
/// Агрегат курса реабилитации для Event Sourcing
/// Использует паттерн Apply для восстановления состояния из событий
/// </summary>
public class RehabilitationCourseAggregate
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? RehabProgramId { get; private set; }
    public RehabFormType FormType { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? PlannedEndDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public CourseStatus Status { get; private set; }
    public string? Diagnosis { get; private set; }
    public string? TreatmentPlan { get; private set; }
    public string? Goals { get; private set; }
    public string? OutcomeNotes { get; private set; }
    public string? Recommendations { get; private set; }
    public Guid? AssignedMobileBrigadeId { get; private set; }
    
    // Версия агрегата для optimistic concurrency
    public int Version { get; private set; }
    
    // Приватный конструктор для восстановления из событий
    private RehabilitationCourseAggregate()
    {
    }
    
    // Приватный конструктор для создания нового агрегата
    private RehabilitationCourseAggregate(Guid id, Guid patientId, DateTime startDate, string goal, Guid? rehabProgramId = null)
    {
        Id = id;
        PatientId = patientId;
        RehabProgramId = rehabProgramId;
        StartDate = startDate;
        Goals = goal;
        Status = CourseStatus.Planned;
        Version = 0;
    }
    
    /// <summary>
    /// Фабричный метод для создания нового курса
    /// </summary>
    public static RehabilitationCourseAggregate Create(Guid id, Guid patientId, DateTime startDate, string goal, Guid? rehabProgramId = null)
    {
        var aggregate = new RehabilitationCourseAggregate(id, patientId, startDate, goal, rehabProgramId);
        return aggregate;
    }
    
    /// <summary>
    /// Восстановление агрегата из потока событий (используется Marten)
    /// </summary>
    public static RehabilitationCourseAggregate CreateEmpty(Guid id)
    {
        return new RehabilitationCourseAggregate { Id = id };
    }
    
    /// <summary>
    /// Применение события CourseStarted
    /// </summary>
    public void Apply(CourseStarted evt)
    {
        Id = evt.CourseId;
        PatientId = evt.PatientId;
        StartDate = evt.StartDate;
        Goals = evt.Goal;
        RehabProgramId = evt.RehabProgramId;
        Status = CourseStatus.Planned;
        Version++;
    }
    
    /// <summary>
    /// Применение события GoalAdded
    /// </summary>
    public void Apply(GoalAdded evt)
    {
        // Обновляем цели (можно расширить для поддержки множественных целей)
        if (!string.IsNullOrEmpty(Goals))
            Goals += $"; {evt.Description}";
        else
            Goals = evt.Description;
        Version++;
    }
    
    /// <summary>
    /// Применение события WorkloadChanged
    /// </summary>
    public void Apply(WorkloadChanged evt)
    {
        // Обновляем план лечения с учетом новой нагрузки
        TreatmentPlan = $"Нагрузка: {evt.NewLevel}. Причина: {evt.Reason}";
        Version++;
    }
    
    /// <summary>
    /// Применение события ProgressRecorded
    /// </summary>
    public void Apply(ProgressRecorded evt)
    {
        // Прогресс записывается в метрики (не изменяет состояние агрегата напрямую)
        // Но можно обновить статус, если нужно
        if (Status == CourseStatus.Planned)
            Status = CourseStatus.Active;
        Version++;
    }
    
    /// <summary>
    /// Применение события CourseCompleted
    /// </summary>
    public void Apply(CourseCompleted evt)
    {
        EndDate = evt.EndDate;
        Status = CourseStatus.Completed;
        OutcomeNotes = evt.OutcomeNotes;
        Recommendations = evt.Recommendations;
        Version++;
    }
}


