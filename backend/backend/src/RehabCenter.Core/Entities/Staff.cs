using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Персонал реабилитационного центра
/// </summary>
public class Staff : BaseEntity
{
    // Персональные данные
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    
    // Контактная информация
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    
    // Профессиональные данные
    public string Position { get; set; } = string.Empty; // Должность
    public string? Specialization { get; set; }
    public string? Qualifications { get; set; } // JSON с квалификациями
    
    // Сертификаты и лицензии
    public string? MedicalLicense { get; set; }
    public DateTime? LicenseExpiryDate { get; set; }
    public string? CertificatesJson { get; set; } // JSON с сертификатами
    
    // Трудоустройство
    public DateTime HireDate { get; set; }
    public DateTime? TerminationDate { get; set; }
    public bool IsActive { get; set; } = true;
    
    // График работы (JSON)
    public string? WorkScheduleJson { get; set; }
    
    /// <summary>
    /// Исключить сотрудника из расписания (не отображать при создании назначений)
    /// </summary>
    public bool ExcludeFromSchedule { get; set; } = false;
    
    // Отпуска и больничные
    public ICollection<StaffAbsence> Absences { get; set; } = new List<StaffAbsence>();
    
    // Связь с пользователем системы
    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    
    // ⭐ OID для интеграции с ЕГИСЗ и РЭМД (ФРМР - Федеральный регистр медицинских работников)
    /// <summary>
    /// OID (Object Identifier) медицинского работника в ФРМР
    /// Используется для интеграции с ЕГИСЗ и генерации CDA R2 документов
    /// </summary>
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? FrmrOid { get; set; } // OID из Федерального регистра медицинских работников
    
    /// <summary>
    /// Дата последней синхронизации OID с ФРМР
    /// </summary>
    public DateTime? FrmrOidSyncDate { get; set; }
    
    // Навигационные свойства
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<MobileBrigade> MobileBrigades { get; set; } = new List<MobileBrigade>();
    public ICollection<ProcedureLog> CompletedProcedures { get; set; } = new List<ProcedureLog>();
    public ICollection<ProgressMetric> MeasuredMetrics { get; set; } = new List<ProgressMetric>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();
    
    // Связи с кабинетами и оборудованием
    public ICollection<StaffRoom> StaffRooms { get; set; } = new List<StaffRoom>();
    public ICollection<Room> PrimaryRooms { get; set; } = new List<Room>(); // Кабинеты, где сотрудник основной
    public ICollection<StaffEquipment> StaffEquipments { get; set; } = new List<StaffEquipment>();
    
    // Связи с услугами
    public ICollection<ServiceStaff> ServiceStaffs { get; set; } = new List<ServiceStaff>();
    
    // Вычисляемое свойство
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}
