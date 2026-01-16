using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Rehab;

/// <summary>
/// Встреча Мультидисциплинарной Бригады (МДБ)
/// Согласно приказу Минздрава РФ 788н
/// </summary>
public class MdtMeeting : BaseEntity
{
    // Связь с эпизодом реабилитации
    [Required]
    public Guid RehabCycleId { get; set; }
    public RehabCycle RehabCycle { get; set; } = null!;

    // Связь с Encounter (услуга "Консилиум")
    [Required]
    public Guid EncounterId { get; set; }
    public Clinical.Encounter Encounter { get; set; } = null!;

    // Номер протокола (для проверок ФОМС)
    /// <summary>
    /// Номер протокола МДБ (формат: МДБ-YYYY-NNNN)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ProtocolNumber { get; set; } = string.Empty;

    // Дата и время встречи
    [Required]
    public DateTime MeetingDate { get; set; }

    // Участники МДБ
    /// <summary>
    /// Список ID участников МДБ (JSON массив)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string ParticipantsJson { get; set; } = "[]"; // [{ "staffId": "...", "role": "Врач", "isPresent": true }]

    // Заключение МДБ
    /// <summary>
    /// Заключение МДБ (текст)
    /// </summary>
    [MaxLength(5000)]
    public string? Conclusion { get; set; }

    // Рекомендации
    /// <summary>
    /// Рекомендации МДБ (текст)
    /// </summary>
    [MaxLength(3000)]
    public string? Recommendations { get; set; }

    // Статус протокола
    [Required]
    public MdtMeetingStatus Status { get; set; } = MdtMeetingStatus.Draft;

    // Связь с целями реабилитации (которые обсуждались)
    public ICollection<RehabGoal> DiscussedGoals { get; set; } = new List<RehabGoal>();

    // Создатель протокола
    [Required]
    public Guid CreatedByStaffId { get; set; }
    public Staff CreatedByStaff { get; set; } = null!;

    // Дата подписания протокола
    public DateTime? SignedAt { get; set; }

    /// <summary>
    /// ID сотрудника, подписавшего протокол
    /// </summary>
    public Guid? SignedByStaffId { get; set; }
    public Staff? SignedByStaff { get; set; }

    // Ссылка на сгенерированный документ
    /// <summary>
    /// ID документа протокола (если сгенерирован)
    /// </summary>
    public Guid? ProtocolDocumentId { get; set; }
    public Document? ProtocolDocument { get; set; }
}

