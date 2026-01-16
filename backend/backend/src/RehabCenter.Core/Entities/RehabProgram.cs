namespace RehabCenter.Core.Entities;

public class RehabProgram : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Type { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    
    // Навигационные свойства
    public ICollection<RehabilitationCourse> RehabilitationCourses { get; set; } = new List<RehabilitationCourse>();
    public ICollection<RehabProgramService> Services { get; set; } = new List<RehabProgramService>();
    public ICollection<RehabProgramICFMapping> ICFMappings { get; set; } = new List<RehabProgramICFMapping>();
    public ICollection<RehabProgramDiagnosisMapping> DiagnosisMappings { get; set; } = new List<RehabProgramDiagnosisMapping>();
}


