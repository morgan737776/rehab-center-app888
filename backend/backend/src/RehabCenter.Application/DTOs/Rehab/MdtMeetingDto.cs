namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для встречи МДБ
/// </summary>
public class MdtMeetingDto
{
    public Guid Id { get; set; }
    public Guid RehabCycleId { get; set; }
    public Guid EncounterId { get; set; }
    
    public string ProtocolNumber { get; set; } = string.Empty;
    public DateTime MeetingDate { get; set; }
    
    public string ParticipantsJson { get; set; } = "[]"; // JSON string
    public List<MdtParticipantDto> Participants { get; set; } = new();
    
    public string? Conclusion { get; set; }
    public string? Recommendations { get; set; }
    
    public Core.Enums.MdtMeetingStatus Status { get; set; }
    
    public Guid CreatedByStaffId { get; set; }
    public string? CreatedByStaffName { get; set; }
    
    public DateTime? SignedAt { get; set; }
    public Guid? SignedByStaffId { get; set; }
    public string? SignedByStaffName { get; set; }
    
    public Guid? ProtocolDocumentId { get; set; }
    
    public List<Guid> DiscussedGoalIds { get; set; } = new();
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// DTO для участника МДБ
/// </summary>
public class MdtParticipantDto
{
    public Guid StaffId { get; set; }
    public string? StaffName { get; set; }
    public string? Role { get; set; } // "Врач", "Медсестра", "Соцработник" и т.д.
    public bool IsPresent { get; set; }
}

