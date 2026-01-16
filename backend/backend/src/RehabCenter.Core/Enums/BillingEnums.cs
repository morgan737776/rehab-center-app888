namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус счёта
/// </summary>
public enum InvoiceStatus
{
    Draft = 0,        // Черновик
    Issued = 1,       // Выставлен
    PartiallyPaid = 2, // Частично оплачен
    Paid = 3,         // Оплачен полностью
    Overdue = 4,      // Просрочен
    Cancelled = 5,    // Отменён
    Refunded = 6      // Возвращён
}

/// <summary>
/// Статус платежа
/// </summary>
public enum PaymentStatus
{
    Pending = 0,      // Ожидает обработки
    Processing = 1,   // В обработке
    Completed = 2,    // Завершён
    Failed = 3,       // Неудачный
    Refunded = 4,     // Возвращён
    Cancelled = 5     // Отменён
}

/// <summary>
/// Тип платежа
/// </summary>
public enum PaymentType
{
    Cash = 0,              // Наличные
    BankCard = 1,          // Банковская карта
    BankTransfer = 2,      // Банковский перевод
    OnlinePayment = 3,     // Онлайн-платёж
    Insurance = 4,         // Страховка/ОМС
    Other = 5              // Другое
}


