using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для случая обслуживания (Encounter)
/// </summary>
public class EncounterDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string? PatientName { get; set; }
    public Guid? StaffId { get; set; }
    public string? StaffName { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public EncounterType Type { get; set; }
    public EncounterStatus Status { get; set; }
    public EncounterClass Class { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? BedOccupancyId { get; set; }
    public string? ChiefComplaint { get; set; }
    public TimeSpan? Duration { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO для создания Encounter
/// </summary>
public class CreateEncounterDto
{
    public Guid PatientId { get; set; }
    public Guid? StaffId { get; set; }
    public DateTime StartTime { get; set; }
    public EncounterType Type { get; set; }
    public EncounterClass Class { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? BedOccupancyId { get; set; }
    public string? ChiefComplaint { get; set; }
}

/// <summary>
/// DTO для обновления Encounter
/// </summary>
public class UpdateEncounterDto
{
    public Guid? StaffId { get; set; }
    public DateTime? EndTime { get; set; }
    public EncounterStatus? Status { get; set; }
    public string? ChiefComplaint { get; set; }
}

