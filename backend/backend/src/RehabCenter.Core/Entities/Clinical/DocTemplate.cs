using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Шаблон для умных осмотров (Smart Assessments)
/// Используется для динамического создания клинических документов
/// </summary>
public class DocTemplate : BaseEntity
{
    /// <summary>
    /// Уникальный код шаблона (например: "LOGO_INITIAL", "PSYCH_FOLLOWUP")
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Code { get; set; } = string.Empty;
    
    /// <summary>
    /// Название шаблона (например: "Первичный осмотр логопеда")
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    
    /// <summary>
    /// Описание шаблона
    /// </summary>
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    /// <summary>
    /// Специальность специалиста
    /// </summary>
    [Required]
    public AssessmentSpecialty Specialty { get; set; }
    
    /// <summary>
    /// Стадия визита (Первичный, Повторный, Заключительный)
    /// </summary>
    [Required]
    public VisitStage VisitStage { get; set; }
    
    /// <summary>
    /// JSON Schema для фронтенда (Formly / JSON Schema)
    /// Описывает структуру полей формы
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string Schema { get; set; } = "{}";
    
    /// <summary>
    /// Шаблон для генерации печатной версии (HTML с плейсхолдерами {{field}})
    /// </summary>
    [Column(TypeName = "text")]
    public string PrintTemplate { get; set; } = string.Empty;
    
    /// <summary>
    /// Активен ли шаблон
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Порядок отображения (для сортировки в списке)
    /// </summary>
    public int DisplayOrder { get; set; } = 0;
    
    /// <summary>
    /// Клинические документы, созданные по этому шаблону
    /// </summary>
    public ICollection<ClinicalDocument> Documents { get; set; } = new List<ClinicalDocument>();
}

