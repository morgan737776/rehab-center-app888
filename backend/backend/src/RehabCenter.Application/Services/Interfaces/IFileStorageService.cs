namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с файловым хранилищем (поддерживает local, S3, Azure Blob)
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Сохранить файл
    /// </summary>
    Task<string> SaveFileAsync(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить файл
    /// </summary>
    Task<Stream> GetFileAsync(string filePath, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Удалить файл
    /// </summary>
    Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить URL файла
    /// </summary>
    string GetFileUrl(string filePath);
    
    /// <summary>
    /// Проверить существование файла
    /// </summary>
    Task<bool> FileExistsAsync(string filePath, CancellationToken cancellationToken = default);
}

