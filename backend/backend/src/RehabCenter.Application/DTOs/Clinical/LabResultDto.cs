namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для лабораторного результата
/// V4.0: Structured Data Capture
/// </summary>
public class LabResultDto
{
    public string Code { get; set; } = string.Empty; // LOINC код или внутренний код
    public string DisplayName { get; set; } = string.Empty; // Название исследования
    public object Value { get; set; } = new(); // Значение (может быть числом, строкой, объектом)
    public string? Unit { get; set; } // Единица измерения
    public string? ReferenceRange { get; set; } // Референсные значения
    public string? Interpretation { get; set; } // Интерпретация (normal, high, low, critical)
    public string? Notes { get; set; } // Дополнительные заметки
}







