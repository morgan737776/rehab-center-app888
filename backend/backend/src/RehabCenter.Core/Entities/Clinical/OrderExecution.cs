using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Выполнение назначения (лист назначений для медсестер)
/// При назначении лекарства на несколько дней создаются несколько записей Execution
/// </summary>
public class OrderExecution : BaseEntity
{
    [Required]
    public Guid OrderId { get; set; }
    public ClinicalOrder Order { get; set; } = null!;
    
    // Запланированное время выполнения
    [Required]
    public DateTime ScheduledTime { get; set; }
    
    // Фактическое время выполнения
    public DateTime? ExecutedTime { get; set; }
    
    // Исполнитель (медсестра/врач)
    public Guid? ExecutedByStaffId { get; set; }
    public Staff? ExecutedByStaff { get; set; }
    
    // Статус выполнения
    [Required]
    public ExecutionStatus Status { get; set; } = ExecutionStatus.Scheduled;
    
    // Примечания
    [MaxLength(1000)]
    public string? Notes { get; set; }
    
    // Результат (для лабораторных исследований)
    [Column(TypeName = "jsonb")]
    public string? Result { get; set; }
    
    // Подпись исполнителя
    public bool IsSigned { get; set; } = false;
    public DateTime? SignedAt { get; set; }
    
    // Аудит
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

