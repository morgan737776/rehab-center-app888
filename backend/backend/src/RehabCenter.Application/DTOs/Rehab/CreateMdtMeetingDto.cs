using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для создания встречи МДБ
/// </summary>
public class CreateMdtMeetingDto
{
    [Required]
    public Guid RehabCycleId { get; set; }
    
    [Required]
    public DateTime MeetingDate { get; set; }
    
    public List<MdtParticipantDto> Participants { get; set; } = new();
    
    public string? Conclusion { get; set; }
    public string? Recommendations { get; set; }
    
    public List<Guid>? DiscussedGoalIds { get; set; }
}

