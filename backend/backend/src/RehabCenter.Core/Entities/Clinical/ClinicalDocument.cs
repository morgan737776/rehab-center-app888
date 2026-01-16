using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Клинический документ (протокол осмотра, выписка, и т.д.)
/// Использует гибридный подход: ключевые поля в колонках, специфические данные в JSONB
/// </summary>
public class ClinicalDocument : BaseEntity
{
    [Required]
    public Guid EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;
    
    // Автор документа
    [Required]
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    // Название документа
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    
    // Ссылка на шаблон
    public Guid? TemplateId { get; set; }
    public DocumentTemplate? Template { get; set; }
    
    // Тип документа
    [Required]
    public ClinicalDocumentType DocumentType { get; set; }

    // V4.0: Тип шаблона для Smart Templates (InitialAssessment, ProgressNote, DischargeSummary)
    [MaxLength(50)]
    public string? TemplateType { get; set; }
    
    // ⭐ КЛЮЧЕВЫЕ ПОЛЯ - ВЫНЕСЕНЫ ИЗ JSONB (для индексации и аналитики)
    // Основной диагноз (для быстрой фильтрации)
    [MaxLength(10)]
    public string? PrimaryDiagnosisICD10 { get; set; } // I20.9
    
    [MaxLength(500)]
    public string? PrimaryDiagnosisDescription { get; set; }
    
    // Витальные показатели (для аналитики)
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public decimal? Temperature { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
    
    // Дата осмотра (для хронологии)
    [Required]
    public DateTime ExaminationDate { get; set; }
    
    // ===== JSONB (для гибкости) =====
    // Только специфические данные, которые не используются в аналитике
    [Required]
    [Column(TypeName = "jsonb")]
    public string StructuredData { get; set; } = "{}";
    
    // Пример структуры JSON:
    // {
    //   "subjective": {
    //     "complaints": "Боль в груди",
    //     "anamnesis": {
    //       "morbi": "Болеет 3 дня",
    //       "vitae": "Хронические заболевания: гипертония, ИБС"
    //     },
    //     "allergies": ["Пенициллин"]
    //   },
    //   "objective": {
    //     "examination": {
    //       "skin": "Бледная",
    //       "respiratory": "ЧДД 18, хрипов нет",
    //       "cardiovascular": "Тоны ясные, ритмичные",
    //       "abdomen": "Мягкий, безболезненный",
    //       "neurological": "Сознание ясное, рефлексы живые"
    //     }
    //   },
    //   "assessment": {
    //     "diagnoses": [
    //       {
    //         "icd10": "I20.9",
    //         "description": "Стенокардия неуточненная",
    //         "type": "main"
    //       },
    //       {
    //         "icd10": "I10",
    //         "description": "Эссенциальная гипертензия",
    //         "type": "concomitant"
    //       }
    //     ]
    //   },
    //   "plan": {
    //     "medications": [
    //       {
    //         "drugId": "...",
    //         "drugName": "Аспирин",
    //         "dose": "100 мг",
    //         "frequency": "1 раз в день",
    //         "duration": "Пожизненно"
    //       }
    //     ],
    //     "procedures": [
    //       {
    //         "serviceId": "...",
    //         "serviceName": "ЭКГ",
    //         "scheduledDate": "2025-11-22"
    //       }
    //     ],
    //     "lab_orders": [
    //       {
    //         "testCode": "CBC",
    //         "testName": "Общий анализ крови"
    //       }
    //     ],
    //     "follow_up": "Явиться через 2 недели"
    //   }
    // }
    
    // Текстовое представление (для полнотекстового поиска)
    [Column(TypeName = "text")]
    public string? TextContent { get; set; }
    
    // Вектор embeddings для семантического поиска (pgvector)
    // Размерность: 1536 (для OpenAI text-embedding-ada-002)
    // ПРИМЕЧАНИЕ: Свойство исключено из маппинга EF Core через ClinicalDocumentConfiguration
    // Если нужно использовать Embedding, примените миграцию AddVectorColumnToClinicalDocuments.sql
    // и удалите builder.Ignore(d => d.Embedding) из конфигурации
    [NotMapped]
    public string? Embedding { get; set; } // Хранится как строка в формате pgvector
    
    // Статус подписания
    public bool IsSigned { get; set; } = false;
    public DateTime? SignedAt { get; set; }
    public Guid? SignedByStaffId { get; set; }
    public Staff? SignedByStaff { get; set; }
    
    // Цифровая подпись (хэш документа)
    [MaxLength(512)]
    public string? DigitalSignature { get; set; }
    
    // ⚠️ Версионирование (УПРОЩЕННЫЙ подход, БЕЗ Event Sourcing!)
    // Каждая правка создает новую версию документа
    public Guid? PreviousVersionId { get; set; }
    public ClinicalDocument? PreviousVersion { get; set; }
    public ICollection<ClinicalDocument> Versions { get; set; } = new List<ClinicalDocument>();
    public int VersionNumber { get; set; } = 1;
    public bool IsCurrentVersion { get; set; } = true; // Только последняя версия активна
    
    // Аудит (упрощенный, без Event Sourcing)
    public Guid CreatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? ModifiedByStaffId { get; set; }
    public DateTime? ModifiedAt { get; set; }
    
    // Аудит и блокировка
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    
    // V4.0: Вложения (файлы) к документу
    public ICollection<DocumentAttachment> Attachments { get; set; } = new List<DocumentAttachment>();
    
    // V4.0: Связь с шаблоном умных осмотров
    public Guid? DocTemplateId { get; set; }
    public DocTemplate? DocTemplate { get; set; }
}

