using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Счёт на оплату
/// </summary>
public class Invoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty; // Номер счёта (генерируется автоматически)
    
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    // Статус счёта
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    
    // Даты
    public DateTime IssueDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public DateTime? PaidDate { get; set; }
    
    // Финансовая информация
    public decimal SubTotal { get; set; } // Сумма без НДС
    public decimal TaxAmount { get; set; } // НДС (если применимо)
    public decimal DiscountAmount { get; set; } // Скидка
    public decimal TotalAmount { get; set; } // Итоговая сумма
    
    // Валюта
    public string Currency { get; set; } = "RUB";
    
    // Дополнительная информация
    public string? Notes { get; set; }
    public string? PaymentTerms { get; set; }
    public string? BillingAddress { get; set; }
    
    // Создан кем
    public Guid CreatedByStaffId { get; set; }
    public Staff CreatedByStaff { get; set; } = null!;
    
    // Навигационные свойства
    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

/// <summary>
/// Позиция в счёте
/// </summary>
public class InvoiceItem : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    
    // Связь с услугой
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }
    
    // Связь с назначением (если выставлен счёт за конкретное назначение)
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    // Описание позиции
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercentage { get; set; } // Процент скидки
    
    // Сумма позиции
    public decimal LineTotal { get; set; } // Quantity * UnitPrice * (1 - DiscountPercentage/100)
    
    // Категория для группировки
    public string? Category { get; set; }
}

/// <summary>
/// Платёж
/// </summary>
public class Payment : BaseEntity
{
    public string PaymentNumber { get; set; } = string.Empty; // Номер платежа
    
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    
    // Статус платежа
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    
    // Тип платежа
    public PaymentType PaymentType { get; set; } = PaymentType.Cash;
    
    // Сумма платежа
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "RUB";
    
    // Дата платежа
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedDate { get; set; }
    
    // Информация о платеже
    public string? TransactionId { get; set; } // ID транзакции от платёжной системы
    public string? PaymentMethodDetails { get; set; } // JSON с деталями метода оплаты
    public string? Notes { get; set; }
    
    // Обработка платежа
    public Guid? ProcessedByStaffId { get; set; }
    public Staff? ProcessedByStaff { get; set; }
}


