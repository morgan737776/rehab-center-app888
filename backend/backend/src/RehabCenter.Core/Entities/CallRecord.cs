using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Запись звонка (обращение потенциального пациента)
/// </summary>
public class CallRecord : BaseEntity
{
    // Уникальный идентификатор звонка
    public string CallNumber { get; set; } = string.Empty; // Автогенерируется: CALL-YYYYMMDD-XXXX

    // Персональные данные
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    
    // Контактная информация
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    
    // Координаты адреса (автогеокодирование)
    public double? AddressLatitude { get; set; }
    public double? AddressLongitude { get; set; }
    
    // Медицинская информация
    public string? DisabilityInfo { get; set; } // Инвалидность (из справочника или текст)
    public string? DiseaseInfo { get; set; }     // Заболевание (МКБ-10 или текст)
    public string? ICD10Code { get; set; }      // Код МКБ-10 (если указан)
    
    // Статус
    public CallRecordStatus Status { get; set; } = CallRecordStatus.New;
    
    // Оператор, принявший звонок
    public Guid OperatorId { get; set; } // StaffId оператора
    public Staff Operator { get; set; } = null!;
    
    // Примечания оператора
    public string? Notes { get; set; }
    
    // Связь с ЭМК (если создана)
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    // Аудио/расшифровка звонка (опционально)
    public string? AudioFilePath { get; set; }
    public string? Transcription { get; set; }
    
    // Дата и время звонка
    public DateTime CallDateTime { get; set; } = DateTime.UtcNow;
    
    // Записи на комиссии
    public ICollection<CommitteeAppointment> CommitteeAppointments { get; set; } = new List<CommitteeAppointment>();
}
