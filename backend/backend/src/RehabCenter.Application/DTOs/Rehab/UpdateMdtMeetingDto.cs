namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для обновления встречи МДБ
/// </summary>
public class UpdateMdtMeetingDto
{
    public DateTime? MeetingDate { get; set; }
    
    public List<MdtParticipantDto>? Participants { get; set; }
    
    public string? Conclusion { get; set; }
    public string? Recommendations { get; set; }
    
    public Core.Enums.MdtMeetingStatus? Status { get; set; }
    
    public List<Guid>? DiscussedGoalIds { get; set; }
}

