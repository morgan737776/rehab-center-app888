namespace RehabCenter.Core.Entities;

/// <summary>
/// Чёрный список (заблокированные лица)
/// </summary>
public class Blacklist : BaseEntity
{
    // Персональные данные (для проверки)
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    
    // Дополнительные идентификаторы
    public string? Phone { get; set; }
    public string? SNILS { get; set; }
    public string? PassportNumber { get; set; }
    
    // Причина добавления
    public string Reason { get; set; } = string.Empty;
    
    // Дата добавления
    public DateTime AddedDate { get; set; } = DateTime.UtcNow;
    
    // Кто добавил
    public Guid AddedByStaffId { get; set; }
    public Staff AddedByStaff { get; set; } = null!;
    
    // Связь с обращением (если добавлен из звонка)
    public Guid? CallRecordId { get; set; }
    public CallRecord? CallRecord { get; set; }
    
    // Связь с записью на комиссию (если добавлен из комиссии)
    public Guid? CommitteeAppointmentId { get; set; }
    public CommitteeAppointment? CommitteeAppointment { get; set; }
    
    // Примечания
    public string? Notes { get; set; }
    
    // Активен ли (можно временно деактивировать)
    public bool IsActive { get; set; } = true;
}





