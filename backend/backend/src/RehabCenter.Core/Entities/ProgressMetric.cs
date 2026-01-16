namespace RehabCenter.Core.Entities;

/// <summary>
/// Метрики прогресса реабилитации (VAS, 6MWT, Бартел и др.)
/// </summary>
public class ProgressMetric : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    public DateTime MeasurementDate { get; set; }
    public string MetricType { get; set; } = string.Empty; // VAS, 6MWT, Barthel, etc.
    
    // VAS (Visual Analog Scale) - шкала боли 0-10
    public double? VASScore { get; set; }
    
    // 6MWT (6-Minute Walk Test) - дистанция в метрах
    public double? SixMinuteWalkDistance { get; set; }
    
    // Индекс Бартел (Barthel Index) - 0-100
    public int? BarthelIndex { get; set; }
    
    // FIM (Functional Independence Measure) - 18-126
    public int? FIMScore { get; set; }
    
    // Общий JSON для других метрик
    public string? CustomMetricsJson { get; set; }
    
    public string? Notes { get; set; }
    
    public Guid? MeasuredByStaffId { get; set; }
    public Staff? MeasuredByStaff { get; set; }
    
    public bool IsBaseline { get; set; } // Исходное измерение
    public bool IsEndline { get; set; }  // Финальное измерение
}


