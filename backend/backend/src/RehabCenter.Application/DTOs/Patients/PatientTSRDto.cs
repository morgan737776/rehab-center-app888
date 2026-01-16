namespace RehabCenter.Application.DTOs.Patients;

public class PatientTSRDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime? ReceivedDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string Status { get; set; } = "Исправен";
    public bool NeedsReplacement { get; set; }
    public DateTime? LastServiceDate { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePatientTSRDto
{
    public Guid PatientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime? ReceivedDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string Status { get; set; } = "Исправен";
    public bool NeedsReplacement { get; set; }
    public DateTime? LastServiceDate { get; set; }
    public string? Notes { get; set; }
}

public class UpdatePatientTSRDto
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime? ReceivedDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string Status { get; set; } = "Исправен";
    public bool NeedsReplacement { get; set; }
    public DateTime? LastServiceDate { get; set; }
    public string? Notes { get; set; }
}



