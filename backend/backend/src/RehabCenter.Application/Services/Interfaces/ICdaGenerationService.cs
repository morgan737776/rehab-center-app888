namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для генерации CDA R2 документов (HL7 Clinical Document Architecture Release 2)
/// Используется для интеграции с ЕГИСЗ и РЭМД (Российская Федерация)
/// </summary>
public interface ICdaGenerationService
{
    /// <summary>
    /// Сгенерировать CDA R2 XML документ из ClinicalDocument
    /// </summary>
    /// <param name="documentId">ID клинического документа</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>XML строка в формате CDA R2</returns>
    Task<string> GenerateCdaR2Async(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Валидировать CDA R2 XML документ через XSD схемы Минздрава
    /// </summary>
    /// <param name="cdaXml">XML документ для валидации</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Результат валидации с ошибками, если есть</returns>
    Task<CdaValidationResult> ValidateCdaR2Async(string cdaXml, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сгенерировать CDA R2 с визуализацией (XSLT трансформация для просмотра)
    /// </summary>
    /// <param name="documentId">ID клинического документа</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>HTML строка для визуализации CDA R2</returns>
    Task<string> GenerateCdaR2HtmlAsync(Guid documentId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат валидации CDA R2 документа
/// </summary>
public class CdaValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string? SchematronValidationResult { get; set; }
}

