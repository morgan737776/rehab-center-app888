using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для выполнения назначения (лист назначений)
/// </summary>
public class OrderExecutionDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string OrderInstructions { get; set; } = string.Empty;
    public DateTime ScheduledTime { get; set; }
    public DateTime? ExecutedTime { get; set; }
    public Guid? ExecutedByStaffId { get; set; }
    public string? ExecutedByStaffName { get; set; }
    public ExecutionStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? Result { get; set; } // JSON string
    public bool IsSigned { get; set; }
    public DateTime? SignedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO для создания выполнения назначения
/// </summary>
public class CreateOrderExecutionDto
{
    public Guid OrderId { get; set; }
    public DateTime ScheduledTime { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// DTO для выполнения назначения (отметка выполнения)
/// </summary>
public class ExecuteOrderDto
{
    public Guid ExecutionId { get; set; }
    public Guid ExecutedByStaffId { get; set; }
    public DateTime ExecutedTime { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public string? Result { get; set; } // JSON string
    public bool IsSigned { get; set; } = true;
}

/// <summary>
/// DTO для фильтрации листа назначений
/// </summary>
public class OrderExecutionFilterDto
{
    public Guid? StaffId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public ExecutionStatus? Status { get; set; }
    public OrderType? OrderType { get; set; }
}

