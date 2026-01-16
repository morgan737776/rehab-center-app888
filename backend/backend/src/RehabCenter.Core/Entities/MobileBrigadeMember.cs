namespace RehabCenter.Core.Entities;

/// <summary>
/// Участник мобильной бригады (для комплектования)
/// </summary>
public class MobileBrigadeMember : BaseEntity
{
    public Guid MobileBrigadeId { get; set; }
    public MobileBrigade MobileBrigade { get; set; } = null!;
    
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    // Роль в бригаде
    public string Role { get; set; } = string.Empty; // "Врач", "Медсестра", "Водитель", "Реабилитолог" и т.д.
    
    // Статус участия
    public bool IsActive { get; set; } = true;
    
    // Дата начала и окончания участия
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? EndDate { get; set; }
    
    // Заметки
    public string? Notes { get; set; }
}






