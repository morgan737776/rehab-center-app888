using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для клинического назначения
/// </summary>
public class ClinicalOrderDto
{
    public Guid Id { get; set; }
    public Guid EncounterId { get; set; }
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public OrderType Type { get; set; }
    public Guid? DrugId { get; set; }
    public string? DrugName { get; set; }
    public string? MedicationDetails { get; set; } // JSON string
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? LabTestCode { get; set; }
    public string? LabTestName { get; set; }
    public string Instructions { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public OrderPriority Priority { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; }
    
    // Выполнение
    public int TotalExecutions { get; set; }
    public int CompletedExecutions { get; set; }
    public int PendingExecutions { get; set; }
}

/// <summary>
/// DTO для создания клинического назначения
/// </summary>
public class CreateClinicalOrderDto
{
    public Guid EncounterId { get; set; }
    public Guid StaffId { get; set; }
    public OrderType Type { get; set; }
    public Guid? DrugId { get; set; }
    public string? MedicationDetails { get; set; } // JSON string
    public Guid? ServiceId { get; set; }
    public string? LabTestCode { get; set; }
    public string? LabTestName { get; set; }
    public string Instructions { get; set; } = string.Empty;
    public OrderPriority Priority { get; set; } = OrderPriority.Routine;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    
    // ⭐ SMART REHAB CORE v4.0: Поля для рецепта
    public string? RecipeNumber { get; set; } // Номер рецепта (требуется для рецептурных препаратов)
    
    // Автоматическое создание выполнений
    public bool AutoCreateExecutions { get; set; } = true;
    public DateTime? FirstExecutionDate { get; set; }
    public int? FrequencyDays { get; set; } // Для лекарств: каждые N дней
    public string? FrequencyPattern { get; set; } // Например: "daily", "twice_daily", "every_8_hours"
}

/// <summary>
/// DTO для обновления клинического назначения
/// </summary>
public class UpdateClinicalOrderDto
{
    public OrderStatus? Status { get; set; }
    public string? Instructions { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

/// <summary>
/// DTO для отмены назначения
/// </summary>
public class CancelClinicalOrderDto
{
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid CancelledByStaffId { get; set; }
}

