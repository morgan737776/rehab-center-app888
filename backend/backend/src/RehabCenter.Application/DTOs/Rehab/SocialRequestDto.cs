namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для социальной заявки
/// </summary>
public class SocialRequestDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid? RehabGoalId { get; set; }
    public Guid? EncounterId { get; set; }
    public Guid CreatedByStaffId { get; set; }
    public string CreatedByStaffName { get; set; } = string.Empty;
    public Core.Enums.SocialRequestType RequestType { get; set; }
    public Core.Enums.RequestPriority Priority { get; set; }
    public Core.Enums.RequestStatus Status { get; set; }
    public string? Description { get; set; }
    public string? Justification { get; set; }
    public string? Notes { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedByStaffId { get; set; }
    public string? ApprovedByStaffName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}



