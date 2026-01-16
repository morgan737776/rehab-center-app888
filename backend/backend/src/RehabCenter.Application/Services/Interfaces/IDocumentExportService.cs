namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для экспорта документов в различные форматы
/// </summary>
public interface IDocumentExportService
{
    /// <summary>
    /// Конвертировать HTML в PDF
    /// </summary>
    Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Конвертировать HTML в DOCX
    /// </summary>
    Task<byte[]> ConvertHtmlToDocxAsync(string htmlContent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Конвертировать HTML в RTF
    /// </summary>
    Task<byte[]> ConvertHtmlToRtfAsync(string htmlContent, CancellationToken cancellationToken = default);
}





