using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Вложение (файл) к клиническому документу
/// </summary>
public class DocumentAttachment : BaseEntity
{
    /// <summary>
    /// Связь с клиническим документом
    /// </summary>
    [Required]
    public Guid ClinicalDocumentId { get; set; }
    public ClinicalDocument ClinicalDocument { get; set; } = null!;
    
    /// <summary>
    /// Имя файла
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string FileName { get; set; } = string.Empty;
    
    /// <summary>
    /// Оригинальное имя файла (как было при загрузке)
    /// </summary>
    [MaxLength(500)]
    public string OriginalFileName { get; set; } = string.Empty;
    
    /// <summary>
    /// MIME тип файла (например: "image/jpeg", "application/pdf", "application/dicom")
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string FileType { get; set; } = string.Empty;
    
    /// <summary>
    /// Размер файла в байтах
    /// </summary>
    public long FileSize { get; set; }
    
    /// <summary>
    /// Путь к файлу в хранилище (URL или путь на диске)
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string StoragePath { get; set; } = string.Empty;
    
    /// <summary>
    /// Описание файла (опционально)
    /// </summary>
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    /// <summary>
    /// Категория файла (например: "Рентген", "ЭКГ", "Фото", "Документ")
    /// </summary>
    [MaxLength(100)]
    public string? Category { get; set; }
    
    /// <summary>
    /// Загружен пользователем (Staff)
    /// </summary>
    [Required]
    public Guid UploadedByStaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    /// <summary>
    /// Дата загрузки
    /// </summary>
    [Required]
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

