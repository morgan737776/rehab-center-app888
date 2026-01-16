using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Клиническое назначение (CPOE - Computerized Physician Order Entry)
/// </summary>
public class ClinicalOrder : BaseEntity
{
    [Required]
    public Guid EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;
    
    // Врач, назначивший
    [Required]
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    // Тип назначения
    [Required]
    public OrderType Type { get; set; }
    
    // Лекарственное назначение
    public Guid? DrugId { get; set; }
    public Drug? Drug { get; set; }
    
    // Детали лекарственного назначения (JSON)
    [Column(TypeName = "jsonb")]
    public string? MedicationDetails { get; set; }
    // Пример: { 
    //   "dose": "500mg", 
    //   "form": "tablets", 
    //   "frequency": "3x/day", 
    //   "route": "oral", 
    //   "duration": "7 days", 
    //   "instructions": "После еды" 
    // }

    // V4.0: Детальные назначения для всех типов (JSONB)
    // Для лекарств: Route, Frequency, Duration, Instructions
    // Для ЛФК: Zone, Intensity, Goal
    // Для Диеты: TableNumber, Comments
    [Column(TypeName = "jsonb")]
    public string? Details { get; set; }
    // Пример для лекарств:
    // {
    //   "route": "oral",
    //   "frequency": "3x/day",
    //   "duration": "7 days",
    //   "instructions": "После еды"
    // }
    // Пример для ЛФК:
    // {
    //   "zone": "Upper extremities",
    //   "intensity": "Moderate",
    //   "goal": "Improve range of motion",
    //   "sessions": 10,
    //   "durationPerSession": "30 minutes"
    // }
    // Пример для Диеты:
    // {
    //   "tableNumber": 5,
    //   "comments": "Ограничение соли",
    //   "calories": 2000,
    //   "protein": 80
    // }
    
    // Назначение услуги/процедуры
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }
    
    // Назначение лабораторного исследования
    [MaxLength(50)]
    public string? LabTestCode { get; set; }
    
    [MaxLength(200)]
    public string? LabTestName { get; set; }
    
    // Инструкции
    [MaxLength(1000)]
    public string Instructions { get; set; } = string.Empty;
    
    // Статус
    [Required]
    public OrderStatus Status { get; set; } = OrderStatus.Ordered;
    
    // Приоритет
    [Required]
    public OrderPriority Priority { get; set; } = OrderPriority.Routine;
    
    // Период действия
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    
    // Связь с выполнением
    public ICollection<OrderExecution> Executions { get; set; } = new List<OrderExecution>();
    
    // Причина отмены (если отменено)
    [MaxLength(500)]
    public string? CancellationReason { get; set; }
    public Guid? CancelledByStaffId { get; set; }
    public Staff? CancelledByStaff { get; set; }
    public DateTime? CancelledAt { get; set; }
    
    // НОВЫЕ ПОЛЯ для лекарственных назначений (Smart Rehab Core v4.0)
    /// <summary>
    /// Номер рецепта (требуется для рецептурных препаратов)
    /// </summary>
    [MaxLength(50)]
    public string? RecipeNumber { get; set; }
    
    /// <summary>
    /// Дата выдачи рецепта
    /// </summary>
    public DateTime? RecipeIssueDate { get; set; }
    
    /// <summary>
    /// Врач, выдавший рецепт
    /// </summary>
    public Guid? RecipeIssuedByStaffId { get; set; }
    public Staff? RecipeIssuedByStaff { get; set; }
    
    // Аудит
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

