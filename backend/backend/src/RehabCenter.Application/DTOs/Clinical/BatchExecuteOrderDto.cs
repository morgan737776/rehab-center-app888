namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для массового выполнения назначений
/// </summary>
public class BatchExecuteOrderDto
{
    /// <summary>
    /// Список ID выполнений для массового выполнения
    /// </summary>
    public List<Guid> ExecutionIds { get; set; } = new();

    /// <summary>
    /// ID медсестры, выполняющей назначения
    /// </summary>
    public Guid ExecutedByStaffId { get; set; }

    /// <summary>
    /// Время выполнения (если не указано, используется текущее время)
    /// </summary>
    public DateTime? ExecutedTime { get; set; }

    /// <summary>
    /// Общие примечания для всех выполнений (опционально)
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Подписать все выполнения
    /// </summary>
    public bool IsSigned { get; set; } = true;
}

/// <summary>
/// Результат массового выполнения назначений
/// </summary>
public class BatchExecuteResultDto
{
    /// <summary>
    /// Количество успешно выполненных назначений
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// Количество назначений с ошибками
    /// </summary>
    public int ErrorCount { get; set; }

    /// <summary>
    /// Список успешно выполненных назначений
    /// </summary>
    public List<OrderExecutionDto> SuccessfulExecutions { get; set; } = new();

    /// <summary>
    /// Список ошибок (ID выполнения -> сообщение об ошибке)
    /// </summary>
    public Dictionary<Guid, string> Errors { get; set; } = new();
}

