namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип клинического документа
/// </summary>
public enum ClinicalDocumentType
{
    /// <summary>
    /// SOAP-протокол осмотра
    /// </summary>
    SOAPNote = 1,
    
    /// <summary>
    /// Дневниковая запись
    /// </summary>
    ProgressNote = 2,
    
    /// <summary>
    /// Выписной эпикриз
    /// </summary>
    DischargeSummary = 3,
    
    /// <summary>
    /// Консультативное заключение
    /// </summary>
    ConsultationNote = 4,
    
    /// <summary>
    /// Протокол процедуры
    /// </summary>
    ProcedureNote = 5,
    
    /// <summary>
    /// Результат лабораторного исследования
    /// </summary>
    LabResult = 6,
    
    /// <summary>
    /// Результат инструментального исследования
    /// </summary>
    ImagingResult = 7
}

