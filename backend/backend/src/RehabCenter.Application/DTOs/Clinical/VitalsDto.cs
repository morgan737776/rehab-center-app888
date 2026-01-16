namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для витальных показателей
/// V4.0: Structured Data Capture
/// </summary>
public class VitalsDto
{
    public decimal? Temperature { get; set; } // Температура тела (°C)
    public int? BloodPressureSystolic { get; set; } // Систолическое АД (mmHg)
    public int? BloodPressureDiastolic { get; set; } // Диастолическое АД (mmHg)
    public int? HeartRate { get; set; } // ЧСС (уд/мин)
    public int? RespiratoryRate { get; set; } // ЧДД (дых/мин)
    public int? SpO2 { get; set; } // Сатурация кислорода (%)
    public decimal? Weight { get; set; } // Вес (кг)
    public decimal? Height { get; set; } // Рост (см)
    public decimal? BMI { get; set; } // Индекс массы тела
    public string? Notes { get; set; } // Дополнительные заметки
}







