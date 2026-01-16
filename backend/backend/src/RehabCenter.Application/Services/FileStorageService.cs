using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using System.IO;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация сервиса для работы с файловым хранилищем
/// Поддерживает: local, Azure Blob Storage, AWS S3
/// </summary>
public class FileStorageService : IFileStorageService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileStorageService> _logger;
    private readonly string _provider;
    private readonly string _basePath;

    public FileStorageService(
        IConfiguration configuration,
        ILogger<FileStorageService> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _provider = configuration["FileStorage:Provider"] ?? "local";
        
        // Получаем путь к корневой директории приложения
        var contentRootPath = AppContext.BaseDirectory;
        // Ищем корневую директорию проекта (поднимаемся на несколько уровней вверх)
        var currentDir = new DirectoryInfo(contentRootPath);
        while (currentDir != null && !File.Exists(Path.Combine(currentDir.FullName, "RehabCenter.API.csproj")))
        {
            currentDir = currentDir.Parent;
        }
        var rootPath = currentDir?.FullName ?? contentRootPath;
        
        _basePath = Path.Combine(rootPath, configuration["FileStorage:LocalPath"] ?? "uploads");
        
        // Создаем базовую директорию если не существует
        if (_provider == "local" && !Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    public async Task<string> SaveFileAsync(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (_provider.ToLower())
            {
                case "azure":
                    return await SaveToAzureBlobAsync(fileStream, fileName, folder, cancellationToken);
                case "aws":
                case "s3":
                    return await SaveToS3Async(fileStream, fileName, folder, cancellationToken);
                case "local":
                default:
                    return await SaveToLocalAsync(fileStream, fileName, folder, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при сохранении файла {FileName} в папку {Folder}", fileName, folder);
            throw;
        }
    }

    public async Task<Stream> GetFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (_provider.ToLower())
            {
                case "azure":
                    return await GetFromAzureBlobAsync(filePath, cancellationToken);
                case "aws":
                case "s3":
                    return await GetFromS3Async(filePath, cancellationToken);
                case "local":
                default:
                    return await GetFromLocalAsync(filePath, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении файла {FilePath}", filePath);
            throw;
        }
    }

    public async Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (_provider.ToLower())
            {
                case "azure":
                    await DeleteFromAzureBlobAsync(filePath, cancellationToken);
                    break;
                case "aws":
                case "s3":
                    await DeleteFromS3Async(filePath, cancellationToken);
                    break;
                case "local":
                default:
                    await DeleteFromLocalAsync(filePath, cancellationToken);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении файла {FilePath}", filePath);
            throw;
        }
    }

    public string GetFileUrl(string filePath)
    {
        switch (_provider.ToLower())
        {
            case "azure":
                var containerName = _configuration["FileStorage:AzureBlob:ContainerName"] ?? "rehabcenter-uploads";
                var connectionString = _configuration["FileStorage:AzureBlob:ConnectionString"];
                // TODO: Реализовать получение URL из Azure Blob
                return $"/api/files/{filePath}";
            case "aws":
            case "s3":
                var bucketName = _configuration["FileStorage:AWS:BucketName"] ?? "rehabcenter-uploads";
                var region = _configuration["FileStorage:AWS:Region"] ?? "us-east-1";
                // TODO: Реализовать получение URL из S3
                return $"https://{bucketName}.s3.{region}.amazonaws.com/{filePath}";
            case "local":
            default:
                return $"/api/files/{filePath}";
        }
    }

    public async Task<bool> FileExistsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (_provider.ToLower())
            {
                case "azure":
                    // TODO: Реализовать проверку в Azure Blob
                    return false;
                case "aws":
                case "s3":
                    // TODO: Реализовать проверку в S3
                    return false;
                case "local":
                default:
                    var fullPath = Path.Combine(_basePath, filePath);
                    return File.Exists(fullPath);
            }
        }
        catch
        {
            return false;
        }
    }

    #region Local Storage

    private async Task<string> SaveToLocalAsync(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken)
    {
        var folderPath = Path.Combine(_basePath, folder);
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        var filePath = Path.Combine(folderPath, fileName);
        using (var file = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await fileStream.CopyToAsync(file, cancellationToken);
        }

        return Path.Combine(folder, fileName).Replace('\\', '/');
    }

    private async Task<Stream> GetFromLocalAsync(string filePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.Combine(_basePath, filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Файл не найден: {filePath}");
        }

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
    }

    private async Task DeleteFromLocalAsync(string filePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.Combine(_basePath, filePath);
        if (File.Exists(fullPath))
        {
            await Task.Run(() => File.Delete(fullPath), cancellationToken);
        }
    }

    #endregion

    #region Azure Blob Storage (TODO: Реализовать при необходимости)

    private async Task<string> SaveToAzureBlobAsync(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken)
    {
        // TODO: Реализовать сохранение в Azure Blob Storage
        _logger.LogWarning("Azure Blob Storage не реализован, используется local storage");
        return await SaveToLocalAsync(fileStream, fileName, folder, cancellationToken);
    }

    private async Task<Stream> GetFromAzureBlobAsync(string filePath, CancellationToken cancellationToken)
    {
        // TODO: Реализовать получение из Azure Blob Storage
        _logger.LogWarning("Azure Blob Storage не реализован, используется local storage");
        return await GetFromLocalAsync(filePath, cancellationToken);
    }

    private async Task DeleteFromAzureBlobAsync(string filePath, CancellationToken cancellationToken)
    {
        // TODO: Реализовать удаление из Azure Blob Storage
        _logger.LogWarning("Azure Blob Storage не реализован, используется local storage");
        await DeleteFromLocalAsync(filePath, cancellationToken);
    }

    #endregion

    #region AWS S3 (TODO: Реализовать при необходимости)

    private async Task<string> SaveToS3Async(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken)
    {
        // TODO: Реализовать сохранение в AWS S3
        _logger.LogWarning("AWS S3 не реализован, используется local storage");
        return await SaveToLocalAsync(fileStream, fileName, folder, cancellationToken);
    }

    private async Task<Stream> GetFromS3Async(string filePath, CancellationToken cancellationToken)
    {
        // TODO: Реализовать получение из AWS S3
        _logger.LogWarning("AWS S3 не реализован, используется local storage");
        return await GetFromLocalAsync(filePath, cancellationToken);
    }

    private async Task DeleteFromS3Async(string filePath, CancellationToken cancellationToken)
    {
        // TODO: Реализовать удаление из AWS S3
        _logger.LogWarning("AWS S3 не реализован, используется local storage");
        await DeleteFromLocalAsync(filePath, cancellationToken);
    }

    #endregion
}

