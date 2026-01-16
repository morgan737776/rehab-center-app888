using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Rehab;

/// <summary>
/// Эпизод реабилитации (цикл)
/// Связывает курс реабилитации с оценкой ШРМ и профилем МКФ
/// </summary>
public class RehabCycle : BaseEntity
{
    // Связь с курсом реабилитации
    [Required]
    public Guid RehabilitationCourseId { get; set; }
    public RehabilitationCourse RehabilitationCourse { get; set; } = null!;

    // Связь с пациентом (для быстрого доступа)
    [Required]
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    // Связь со случаем обслуживания (для контекста)
    public Guid? EncounterId { get; set; }
    public Clinical.Encounter? Encounter { get; set; }

    // ШРМ (Шкала Реабилитационной Маршрутизации) - критично для ОМС
    /// <summary>
    /// Балл ШРМ (0-6): 0 = полная зависимость, 6 = полная независимость
    /// </summary>
    [Range(0, 6)]
    public int? ShrmScore { get; set; }

    /// <summary>
    /// Дата оценки ШРМ
    /// </summary>
    public DateTime? ShrmAssessmentDate { get; set; }

    /// <summary>
    /// ID сотрудника, выполнившего оценку ШРМ
    /// </summary>
    public Guid? ShrmAssessedByStaffId { get; set; }
    public Staff? ShrmAssessedByStaff { get; set; }

    // МКФ профиль (JSONB)
    /// <summary>
    /// "Портрет" пациента по доменам МКФ в формате JSON
    /// Структура: { "b110": 2, "d450": 3, "e115": 1, ... }
    /// где ключ - код МКФ, значение - оценка (0-4)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? IcfProfile { get; set; }

    /// <summary>
    /// Дата создания МКФ профиля
    /// </summary>
    public DateTime? IcfProfileDate { get; set; }

    /// <summary>
    /// ID сотрудника, создавшего МКФ профиль
    /// </summary>
    public Guid? IcfProfileCreatedByStaffId { get; set; }
    public Staff? IcfProfileCreatedByStaff { get; set; }

    // Период эпизода
    [Required]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    // Статус эпизода
    [Required]
    public RehabCycleStatus Status { get; set; } = RehabCycleStatus.Active;

    // Примечания
    [MaxLength(2000)]
    public string? Notes { get; set; }

    // Связь с планом реабилитации (если создан)
    public Guid? RehabPlanId { get; set; }
    public RehabPlan? RehabPlan { get; set; }

    // Связь с МДБ встречами
    public ICollection<MdtMeeting> MdtMeetings { get; set; } = new List<MdtMeeting>();
}

