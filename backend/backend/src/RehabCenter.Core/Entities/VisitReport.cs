namespace RehabCenter.Core.Entities;

/// <summary>
/// Отчет о визите с фото, видео и подписью
/// </summary>
public class VisitReport : BaseEntity
{
    public Guid VisitId { get; set; }
    public MobileVisit Visit { get; set; } = null!;
    
    // Основная информация
    public string ReportText { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; } = DateTime.UtcNow;
    
    // Медиа файлы
    public ICollection<ReportMedia> MediaFiles { get; set; } = new List<ReportMedia>();
    
    // Подписи
    public string? StaffSignature { get; set; } // Base64 изображение подписи
    public string? PatientSignature { get; set; } // Base64 изображение подписи
    public DateTime? StaffSignatureDate { get; set; }
    public DateTime? PatientSignatureDate { get; set; }
    
    // Результаты процедур
    public string? ProcedureResults { get; set; } // JSON с результатами
    public string? Recommendations { get; set; }
    
    // Интеграция с ЭМК
    public bool SyncedToEMK { get; set; } = false;
    public DateTime? SyncedToEMKDate { get; set; }
    public string? EMKSyncError { get; set; }
    
    // Соответствие ФЗ-152
    public bool DataProtectionCompliant { get; set; } = true;
    public DateTime? ConsentDate { get; set; } // Дата согласия на обработку персональных данных
}

/// <summary>
/// Медиа файл в отчете (фото/видео)
/// </summary>
public class ReportMedia : BaseEntity
{
    public Guid ReportId { get; set; }
    public VisitReport Report { get; set; } = null!;
    
    public MediaType Type { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public long FileSizeBytes { get; set; }
    public string? MimeType { get; set; }
    
    // Метаданные
    public DateTime? CapturedAt { get; set; } // Время съемки
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Description { get; set; }
    
    // Соответствие ФЗ-152
    public bool ContainsPersonalData { get; set; } = false;
    public bool PatientConsentGiven { get; set; } = false;
}

public enum MediaType
{
    Photo,
    Video,
    Audio,
    Document
}

/// <summary>
/// Услуга, оказанная во время визита
/// </summary>
public class VisitService : BaseEntity
{
    public Guid VisitId { get; set; }
    public MobileVisit Visit { get; set; } = null!;
    
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    
    public Guid? StaffId { get; set; }
    public Staff? Staff { get; set; }
    
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int DurationMinutes { get; set; }
    
    public string? Notes { get; set; }
    public string? Results { get; set; } // JSON с результатами
}






