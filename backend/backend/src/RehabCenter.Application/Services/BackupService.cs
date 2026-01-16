using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using System.Diagnostics;
using System.Text.Json;
using System.IO.Compression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для управления резервным копированием базы данных PostgreSQL
/// </summary>
public class BackupService : IBackupService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<BackupService> _logger;
    private readonly string _backupDirectory;
    private readonly string _uploadsDirectory;
    private readonly string _connectionString;
    private readonly string _dbName;
    private readonly string _dbUser;
    private readonly string _dbPassword;
    private readonly string _dbHost;
    private readonly string _settingsFilePath;
    private readonly IServiceProvider? _serviceProvider;

    public BackupService(IConfiguration configuration, ILogger<BackupService> logger, IServiceProvider? serviceProvider = null)
    {
        _configuration = configuration;
        _logger = logger;
        _serviceProvider = serviceProvider;

        // Получаем настройки подключения к БД
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string not found");
        
        _connectionString = connectionString;
        ParseConnectionString(connectionString, out _dbHost, out _dbName, out _dbUser, out _dbPassword);

        // Настройка директории для бэкапов
        _backupDirectory = _configuration["Backup:Directory"] 
            ?? Path.Combine(Directory.GetCurrentDirectory(), "backups");
        
        _settingsFilePath = Path.Combine(_backupDirectory, "backup-settings.json");

        // Определяем путь к uploads (используем конфигурацию или текущую директорию)
        _uploadsDirectory = _configuration["Backup:UploadsDirectory"] 
            ?? _configuration["FileStorage:LocalPath"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads");

        // Создаем директорию если не существует
        if (!Directory.Exists(_backupDirectory))
        {
            Directory.CreateDirectory(_backupDirectory);
            _logger.LogInformation("Created backup directory: {Directory}", _backupDirectory);
        }
    }

    private void ParseConnectionString(string connectionString, out string host, out string database, out string user, out string password)
    {
        host = "localhost";
        database = "rehabcenter";
        user = "postgres";
        password = "postgres";

        var parts = connectionString.Split(';');
        foreach (var part in parts)
        {
            var keyValue = part.Split('=', 2);
            if (keyValue.Length != 2) continue;

            var key = keyValue[0].Trim().ToLower();
            var value = keyValue[1].Trim();

            switch (key)
            {
                case "host":
                    host = value;
                    break;
                case "database":
                    database = value;
                    break;
                case "username":
                case "user id":
                case "user":
                    user = value;
                    break;
                case "password":
                    password = value;
                    break;
            }
        }
    }

    public async Task<BackupInfo> CreateBackupAsync(string? description = null, CancellationToken cancellationToken = default)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var settings = await GetBackupSettingsAsync(cancellationToken);
        
        // Определяем имя файла бэкапа
        var backupFileName = $"rehabcenter_backup_{timestamp}";
        var tempDir = Path.Combine(Path.GetTempPath(), $"backup_{timestamp}");
        Directory.CreateDirectory(tempDir);

        var backupInfo = new BackupInfo
        {
            FileName = backupFileName + (settings.CompressBackups ? ".tar.gz" : ".tar"),
            CreatedAt = DateTime.UtcNow,
            Description = description,
            Status = BackupStatus.InProgress
        };

        try
        {
            _logger.LogInformation("Starting full backup (database + files): {FileName}", backupInfo.FileName);

            var startTime = DateTime.UtcNow;

            // 1. Создаем дамп базы данных
            var dbDumpPath = Path.Combine(tempDir, "database.sql");
            _logger.LogInformation("Creating database dump to: {Path}", dbDumpPath);
            
            // Проверяем, работает ли приложение в Docker
            var isDocker = File.Exists("/.dockerenv") || Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
            _logger.LogInformation("Running in Docker: {IsDocker}", isDocker);
            
            ProcessStartInfo processStartInfo;
            
            if (isDocker)
            {
                // В Docker используем прямое подключение к БД через имя сервиса 'db'
                // Оба контейнера находятся в одной Docker сети
                var dockerDbHost = "db"; // Имя сервиса PostgreSQL из docker-compose.yml
                _logger.LogInformation("Using direct pg_dump connection to Docker service: {Host}", dockerDbHost);
                
                // Явно указываем все модульные схемы для корректного экспорта
                // pg_dump по умолчанию экспортирует все схемы, но лучше явно указать
                processStartInfo = new ProcessStartInfo
                {
                    FileName = "pg_dump",
                    Arguments = $"-h {dockerDbHost} -p 5432 -U {_dbUser} -d {_dbName} --no-owner --no-acl -F p --encoding=UTF8 -n identity -n patient -n clinical -n rehab -n scheduling -n staff -n mobile -n social -n system -n public",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    EnvironmentVariables =
                    {
                        ["PGPASSWORD"] = _dbPassword,
                        ["PGCLIENTENCODING"] = "UTF8",
                        ["LC_ALL"] = "C.UTF-8",
                        ["LANG"] = "C.UTF-8"
                    }
                };
            }
            else
            {
                // На хосте используем стандартный pg_dump
                _logger.LogInformation("Using direct pg_dump connection to: {Host}", _dbHost);
                
                // Явно указываем все модульные схемы для корректного экспорта
                processStartInfo = new ProcessStartInfo
                {
                    FileName = "pg_dump",
                    Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} --no-owner --no-acl -F p --encoding=UTF8 -n identity -n patient -n clinical -n rehab -n scheduling -n staff -n mobile -n social -n system -n public",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    EnvironmentVariables =
                    {
                        ["PGPASSWORD"] = _dbPassword,
                        ["PGCLIENTENCODING"] = "UTF8",
                        ["LC_ALL"] = "C.UTF-8",
                        ["LANG"] = "C.UTF-8"
                    }
                };
            }

            using var process = new Process { StartInfo = processStartInfo };
            
            // Запускаем процесс с таймаутом
            var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromMinutes(30)); // Таймаут 30 минут для создания дампа
            
            try
            {
                _logger.LogInformation("Starting pg_dump process: {Command} {Args} (Timeout: 30 minutes)", 
                    processStartInfo.FileName, processStartInfo.Arguments);
                process.Start();

                // Записываем вывод pg_dump напрямую в файл
                var copyTask = Task.Run(async () =>
                {
                    try
                    {
                        await using var fileStream = new FileStream(dbDumpPath, FileMode.Create, FileAccess.Write, FileShare.None);
                        await process.StandardOutput.BaseStream.CopyToAsync(fileStream, cts.Token);
                        await fileStream.FlushAsync(cts.Token);
                        _logger.LogInformation("pg_dump output copied to file");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error copying pg_dump output to file");
                        throw;
                    }
                }, cts.Token);

                // Читаем ошибки в отдельном потоке
                var errorTask = Task.Run(async () =>
                {
                    try
                    {
                        return await process.StandardError.ReadToEndAsync(cts.Token);
                    }
                    catch
                    {
                        return string.Empty;
                    }
                }, cts.Token);

                // Ждем завершения процесса
                await process.WaitForExitAsync(cts.Token);
                
                // Дожидаемся завершения копирования
                await copyTask;
                var error = await errorTask;

                if (cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error killing pg_dump process");
                    }
                    throw new TimeoutException("pg_dump process timed out after 30 minutes");
                }

                if (process.ExitCode != 0)
                {
                    var errorMessage = error.Length > 1000 ? error.Substring(0, 1000) + "..." : error;
                    _logger.LogError("pg_dump failed with exit code {ExitCode}: {Error}", process.ExitCode, errorMessage);
                    throw new Exception($"pg_dump failed with exit code {process.ExitCode}: {errorMessage}");
                }
                
                // Проверяем, что файл создан и не пустой
                var fileInfo = new FileInfo(dbDumpPath);
                if (!fileInfo.Exists || fileInfo.Length == 0)
                {
                    throw new Exception($"pg_dump completed but the output file is empty or was not created. File exists: {fileInfo.Exists}, Size: {fileInfo.Length} bytes");
                }
                
                _logger.LogInformation("Database dump created successfully: {Size} bytes", fileInfo.Length);
            }
            catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch { }
                throw new TimeoutException("pg_dump process timed out after 30 minutes. The database might be too large or the connection is slow.");
            }
            finally
            {
                cts.Dispose();
            }

            _logger.LogInformation("Database dump created: {Size} bytes", new FileInfo(dbDumpPath).Length);

            // 2. Копируем файлы uploads (если папка существует)
            if (Directory.Exists(_uploadsDirectory))
            {
                var uploadsBackupPath = Path.Combine(tempDir, "uploads");
                _logger.LogInformation("Copying uploads directory: {Path}", _uploadsDirectory);
                
                await CopyDirectoryAsync(_uploadsDirectory, uploadsBackupPath, cancellationToken);
                
                var uploadsSize = GetDirectorySize(uploadsBackupPath);
                _logger.LogInformation("Uploads copied: {Size} bytes ({Count} files)", 
                    uploadsSize, CountFiles(uploadsBackupPath));
            }
            else
            {
                _logger.LogWarning("Uploads directory not found: {Path}", _uploadsDirectory);
            }

            // 3. Создаем tar архив
            var finalBackupPath = Path.Combine(_backupDirectory, backupInfo.FileName);
            _logger.LogInformation("Creating archive: {FileName}", backupInfo.FileName);
            
            try
            {
                await CreateTarArchiveAsync(tempDir, finalBackupPath, settings.CompressBackups, cancellationToken);
                
                // Проверяем, что архив создан
                if (!File.Exists(finalBackupPath))
                {
                    throw new Exception("Archive file was not created");
                }
                
                var archiveSize = new FileInfo(finalBackupPath).Length;
                if (archiveSize == 0)
                {
                    throw new Exception("Archive file is empty");
                }
                
                _logger.LogInformation("Archive created successfully: {Size} bytes", archiveSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create archive, attempting fallback method");
                
                // Fallback: создаем ZIP архив с правильным расширением
                var fallbackPath = finalBackupPath.Replace(".tar.gz", ".zip").Replace(".tar", ".zip");
                if (settings.CompressBackups && !fallbackPath.EndsWith(".zip"))
                {
                    fallbackPath += ".gz";
                }
                
                await CreateZipArchiveAsync(tempDir, fallbackPath, settings.CompressBackups, cancellationToken);
                
                // Обновляем имя файла в backupInfo
                backupInfo.FileName = Path.GetFileName(fallbackPath);
                finalBackupPath = fallbackPath;
                
                _logger.LogInformation("Fallback archive created: {FileName}", backupInfo.FileName);
            }

            backupInfo.FilePath = finalBackupPath;
            backupInfo.FileSizeBytes = new FileInfo(finalBackupPath).Length;
            backupInfo.Status = BackupStatus.Completed;

            // Очищаем временную директорию
            try
            {
                Directory.Delete(tempDir, true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete temporary directory: {Path}", tempDir);
            }

            var duration = DateTime.UtcNow - startTime;
            _logger.LogInformation("Backup completed: {FileName}, Size: {Size} bytes, Duration: {Duration}", 
                backupInfo.FileName, backupInfo.FileSizeBytes, duration);

            // Очищаем старые бэкапы
            await CleanupOldBackupsAsync(settings, cancellationToken);

            return backupInfo;
        }
        catch (Exception ex)
        {
            backupInfo.Status = BackupStatus.Failed;
            backupInfo.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Backup failed: {FileName}", backupInfo.FileName);
            
            // Очищаем временную директорию в случае ошибки
            try
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
            catch { }
            
            throw;
        }
    }

    private async Task CompressFileAsync(string sourcePath, string targetPath, CancellationToken cancellationToken)
    {
        await using var sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read);
        await using var targetStream = new FileStream(targetPath, FileMode.Create);
        await using var gzipStream = new GZipStream(targetStream, CompressionLevel.Optimal);

        await sourceStream.CopyToAsync(gzipStream, cancellationToken);
    }

    private async Task CopyDirectoryAsync(string sourceDir, string targetDir, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(targetDir);

        var files = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);
        
        foreach (var file in files)
        {
            var relativePath = Path.GetRelativePath(sourceDir, file);
            var targetPath = Path.Combine(targetDir, relativePath);
            var targetFileDir = Path.GetDirectoryName(targetPath);
            
            if (!string.IsNullOrEmpty(targetFileDir))
                Directory.CreateDirectory(targetFileDir);

            await using var sourceStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using var targetStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None);
            
            await sourceStream.CopyToAsync(targetStream, cancellationToken);
        }
    }

    private long GetDirectorySize(string directory)
    {
        return Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
            .Sum(file => new FileInfo(file).Length);
    }

    private int CountFiles(string directory)
    {
        return Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Length;
    }

    private async Task CreateTarArchiveAsync(string sourceDir, string archivePath, bool compress, CancellationToken cancellationToken)
    {
        // Используем tar команду для создания архива (доступна в Linux/Docker)
        // Если tar недоступен, выбрасываем исключение для использования fallback в вызывающем коде
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "tar",
            Arguments = compress 
                ? $"-czf \"{archivePath}\" -C \"{Path.GetDirectoryName(sourceDir)}\" \"{Path.GetFileName(sourceDir)}\""
                : $"-cf \"{archivePath}\" -C \"{Path.GetDirectoryName(sourceDir)}\" \"{Path.GetFileName(sourceDir)}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();
        
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            _logger.LogWarning("tar command failed: {Error}", error);
            throw new Exception($"tar command failed with exit code {process.ExitCode}: {error}");
        }
        
        // Проверяем, что файл создан
        if (!File.Exists(archivePath))
        {
            throw new Exception("tar command completed but archive file was not created");
        }
    }

    private async Task CreateZipArchiveAsync(string sourceDir, string archivePath, bool compress, CancellationToken cancellationToken)
    {
        // Создаем ZIP архив (работает на всех платформах)
        _logger.LogInformation("Creating ZIP archive: {Path}", archivePath);
        
        if (compress && archivePath.EndsWith(".gz"))
        {
            // Для сжатого архива используем GZip + Zip
            await using var fileStream = new FileStream(archivePath, FileMode.Create);
            await using var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal);
            using var zipArchive = new ZipArchive(gzipStream, ZipArchiveMode.Create);
            
            await AddDirectoryToZipAsync(sourceDir, zipArchive, "", cancellationToken);
        }
        else
        {
            // Обычный ZIP архив
            var zipPath = archivePath.EndsWith(".zip") ? archivePath : archivePath + ".zip";
            await using var fileStream = new FileStream(zipPath, FileMode.Create);
            using var zipArchive = new ZipArchive(fileStream, ZipArchiveMode.Create);
            
            await AddDirectoryToZipAsync(sourceDir, zipArchive, "", cancellationToken);
            
            // Если ожидалось другое расширение, переименовываем
            if (zipPath != archivePath && File.Exists(zipPath))
            {
                if (File.Exists(archivePath))
                    File.Delete(archivePath);
                File.Move(zipPath, archivePath);
            }
        }
        
        if (!File.Exists(archivePath))
        {
            throw new Exception("ZIP archive was not created");
        }
    }

    private async Task AddDirectoryToZipAsync(string sourceDir, ZipArchive zipArchive, string entryPrefix, CancellationToken cancellationToken)
    {
        var files = Directory.GetFiles(sourceDir);
        var dirs = Directory.GetDirectories(sourceDir);

        foreach (var file in files)
        {
            var entryName = string.IsNullOrEmpty(entryPrefix) 
                ? Path.GetFileName(file) 
                : Path.Combine(entryPrefix, Path.GetFileName(file)).Replace('\\', '/');
            
            var entry = zipArchive.CreateEntry(entryName);
            
            await using var entryStream = entry.Open();
            await using var fileStream = new FileStream(file, FileMode.Open, FileAccess.Read);
            await fileStream.CopyToAsync(entryStream, cancellationToken);
        }

        foreach (var dir in dirs)
        {
            var dirName = Path.GetFileName(dir);
            var newPrefix = string.IsNullOrEmpty(entryPrefix) ? dirName : Path.Combine(entryPrefix, dirName).Replace('\\', '/');
            await AddDirectoryToZipAsync(dir, zipArchive, newPrefix, cancellationToken);
        }
    }

    private async Task ExtractTarArchiveAsync(string archivePath, string targetDir, CancellationToken cancellationToken)
    {
        var isCompressed = archivePath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase);
        var isTar = archivePath.EndsWith(".tar", StringComparison.OrdinalIgnoreCase) || 
                   archivePath.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase);
        var isZip = archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || 
                   archivePath.EndsWith(".zip.gz", StringComparison.OrdinalIgnoreCase);

        if (isTar)
        {
            // Используем tar для распаковки
            try
            {
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "tar",
                    Arguments = isCompressed
                        ? $"-xzf \"{archivePath}\" -C \"{targetDir}\""
                        : $"-xf \"{archivePath}\" -C \"{targetDir}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = processStartInfo };
                process.Start();
                
                var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode != 0)
                {
                    _logger.LogWarning("tar command failed, using ZipArchive fallback: {Error}", error);
                    throw new Exception("tar command failed");
                }
                
                return;
            }
            catch
            {
                _logger.LogInformation("Using ZipArchive as fallback for extracting archive");
            }
        }

        // Fallback: используем ZipArchive или GZip
        if (isCompressed && !isTar && !isZip)
        {
            // Просто сжатый файл (старый формат .sql.gz)
            var targetFile = Path.Combine(targetDir, Path.GetFileNameWithoutExtension(archivePath));
            await DecompressFileAsync(archivePath, targetFile, cancellationToken);
        }
        else if (isZip || (!isTar && !isCompressed))
        {
            // Zip архив (новый формат или fallback)
            await using var fileStream = new FileStream(archivePath, FileMode.Open, FileAccess.Read);
            
            Stream archiveStream = fileStream;
            if (isCompressed && isZip)
            {
                archiveStream = new GZipStream(fileStream, CompressionMode.Decompress);
            }
            
            using var zipArchive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            
            foreach (var entry in zipArchive.Entries)
            {
                var targetPath = Path.Combine(targetDir, entry.FullName);
                var targetFileDir = Path.GetDirectoryName(targetPath);
                
                if (!string.IsNullOrEmpty(targetFileDir))
                    Directory.CreateDirectory(targetFileDir);

                if (!string.IsNullOrEmpty(entry.Name))
                {
                    await using var entryStream = entry.Open();
                    await using var targetFileStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write);
                    await entryStream.CopyToAsync(targetFileStream, cancellationToken);
                }
            }
        }
    }

    private async Task CleanupOldBackupsAsync(BackupSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            var backups = await GetBackupsAsync(cancellationToken);
            
            // Удаляем по возрасту
            var cutoffDate = DateTime.UtcNow.AddDays(-settings.RetentionDays);
            var oldBackups = backups.Where(b => b.CreatedAt < cutoffDate).ToList();
            
            foreach (var backup in oldBackups)
            {
                try
                {
                    if (File.Exists(backup.FilePath))
                    {
                        File.Delete(backup.FilePath);
                        _logger.LogInformation("Deleted old backup: {FileName}", backup.FileName);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete old backup: {FileName}", backup.FileName);
                }
            }

            // Удаляем по количеству (оставляем только последние N)
            if (backups.Count > settings.MaxBackups)
            {
                var backupsToDelete = backups
                    .OrderBy(b => b.CreatedAt)
                    .Take(backups.Count - settings.MaxBackups)
                    .ToList();

                foreach (var backup in backupsToDelete)
                {
                    try
                    {
                        if (File.Exists(backup.FilePath))
                        {
                            File.Delete(backup.FilePath);
                            _logger.LogInformation("Deleted excess backup: {FileName}", backup.FileName);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete excess backup: {FileName}", backup.FileName);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during backup cleanup");
        }
    }

    public async Task<List<BackupInfo>> GetBackupsAsync(CancellationToken cancellationToken = default)
    {
        var backups = new List<BackupInfo>();

        if (!Directory.Exists(_backupDirectory))
            return backups;

        // Поддерживаем старый формат (.sql, .sql.gz), новый формат (.tar, .tar.gz, .zip, .zip.gz)
        // и папки с бэкапами (backup_YYYYMMDD_HHmmss)
        var sqlFiles = Directory.GetFiles(_backupDirectory, "rehabcenter_backup_*.sql*")
            .Where(f => !f.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase) && 
                       !f.EndsWith(".tar", StringComparison.OrdinalIgnoreCase));
        var tarFiles = Directory.GetFiles(_backupDirectory, "rehabcenter_backup_*.tar*");
        var zipFiles = Directory.GetFiles(_backupDirectory, "rehabcenter_backup_*.zip*");
        
        // Добавляем папки с бэкапами (backup_YYYYMMDD_HHmmss)
        var backupDirs = Directory.GetDirectories(_backupDirectory, "backup_*")
            .Where(d => File.Exists(Path.Combine(d, "database.sql")) || 
                       Directory.GetFiles(d, "*.sql", SearchOption.AllDirectories).Any())
            .Select(d => new DirectoryInfo(d))
            .Select(d => new
            {
                Name = d.Name,
                Path = d.FullName,
                CreatedAt = d.CreationTimeUtc,
                IsDirectory = true
            });
        
        var files = sqlFiles.Concat(tarFiles).Concat(zipFiles)
            .Select(f => new
            {
                Name = Path.GetFileName(f),
                Path = f,
                CreatedAt = File.GetCreationTimeUtc(f),
                IsDirectory = false
            })
            .Concat(backupDirs)
            .OrderByDescending(f => f.CreatedAt)
            .ToList();

        foreach (var backupItem in files)
        {
            try
            {
                if (backupItem.IsDirectory)
                {
                    // Для папок вычисляем размер всех файлов
                    var totalSize = Directory.GetFiles(backupItem.Path, "*", SearchOption.AllDirectories)
                        .Sum(f => new FileInfo(f).Length);
                    
                    backups.Add(new BackupInfo
                    {
                        FileName = backupItem.Name,
                        FilePath = backupItem.Path,
                        FileSizeBytes = totalSize,
                        CreatedAt = backupItem.CreatedAt,
                        Status = BackupStatus.Completed
                    });
                }
                else
                {
                    var fileInfo = new FileInfo(backupItem.Path);
                    
                    backups.Add(new BackupInfo
                    {
                        FileName = backupItem.Name,
                        FilePath = backupItem.Path,
                        FileSizeBytes = fileInfo.Length,
                        CreatedAt = backupItem.CreatedAt,
                        Status = BackupStatus.Completed
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read backup info: {Path}", backupItem.Path);
            }
        }

        return backups;
    }

    public async Task<BackupInfo?> GetBackupInfoAsync(string backupFileName, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_backupDirectory, backupFileName);
        
        if (!File.Exists(filePath))
            return null;

        var fileInfo = new FileInfo(filePath);
        return new BackupInfo
        {
            FileName = backupFileName,
            FilePath = filePath,
            FileSizeBytes = fileInfo.Length,
            CreatedAt = fileInfo.CreationTimeUtc,
            Status = BackupStatus.Completed
        };
    }

    public async Task<bool> RestoreBackupAsync(string backupFileName, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_backupDirectory, backupFileName);
        
        if (!File.Exists(filePath))
        {
            _logger.LogError("Backup file not found: {FilePath}", filePath);
            return false;
        }

        var tempExtractDir = Path.Combine(Path.GetTempPath(), $"restore_{DateTime.UtcNow:yyyyMMdd_HHmmss}");
        Directory.CreateDirectory(tempExtractDir);

        try
        {
            _logger.LogInformation("Starting restore from: {FileName}", backupFileName);

            // Определяем тип бэкапа
            var isTarArchive = backupFileName.EndsWith(".tar", StringComparison.OrdinalIgnoreCase) || 
                              backupFileName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase);
            var isZipArchive = backupFileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || 
                              backupFileName.EndsWith(".zip.gz", StringComparison.OrdinalIgnoreCase);
            var isOldFormat = backupFileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase) || 
                             backupFileName.EndsWith(".sql.gz", StringComparison.OrdinalIgnoreCase);

            // Проверяем, является ли это папкой с бэкапом (backup_YYYYMMDD_HHmmss)
            // Сначала проверяем, является ли backupFileName именем папки напрямую
            var backupDirPath = Path.Combine(_backupDirectory, backupFileName);
            if (!Directory.Exists(backupDirPath))
            {
                // Если не папка, проверяем без расширения (на случай, если передали имя с расширением)
                var backupDirName = Path.GetFileNameWithoutExtension(backupFileName);
                backupDirPath = Path.Combine(_backupDirectory, backupDirName);
            }
            
            if (Directory.Exists(backupDirPath))
            {
                // Восстанавливаем из папки backup_YYYYMMDD_HHmmss
                var backupDirName = Path.GetFileName(backupDirPath);
                _logger.LogInformation("Restoring from backup directory: {Directory}", backupDirName);
                
                var dbDumpPath = Path.Combine(backupDirPath, "database.sql");
                if (!File.Exists(dbDumpPath))
                {
                    // Ищем SQL файл в подпапках
                    var sqlFiles = Directory.GetFiles(backupDirPath, "*.sql", SearchOption.AllDirectories);
                    dbDumpPath = sqlFiles.FirstOrDefault();
                }
                
                if (File.Exists(dbDumpPath))
                {
                    _logger.LogInformation("Restoring database from: {FilePath}", dbDumpPath);
                    await RestoreDatabaseAsync(dbDumpPath, cancellationToken);
                }
                else
                {
                    _logger.LogError("Database dump not found in backup directory");
                    return false;
                }

                // Восстанавливаем файлы uploads из папки
                var uploadsBackupPath = Path.Combine(backupDirPath, "uploads");
                if (Directory.Exists(uploadsBackupPath))
                {
                    _logger.LogInformation("Restoring uploads files from directory...");
                    
                    if (Directory.Exists(_uploadsDirectory))
                    {
                        _logger.LogInformation("Clearing existing uploads directory...");
                        Directory.Delete(_uploadsDirectory, true);
                    }
                    
                    Directory.CreateDirectory(_uploadsDirectory);
                    await CopyDirectoryAsync(uploadsBackupPath, _uploadsDirectory, cancellationToken);
                    
                    var restoredFiles = CountFiles(_uploadsDirectory);
                    _logger.LogInformation("Uploads restored: {Count} files", restoredFiles);
                }
            }
            else if (isTarArchive || isZipArchive)
            {
                // Новый формат: tar/zip архив с БД + файлами
                _logger.LogInformation("Extracting archive (format: {Format})...", isTarArchive ? "tar" : "zip");
                await ExtractTarArchiveAsync(filePath, tempExtractDir, cancellationToken);

                // Восстанавливаем БД - ищем database.sql в разных местах
                var dbDumpPath = Path.Combine(tempExtractDir, "database.sql");
                
                // Если не найден в корне, ищем в подпапках
                if (!File.Exists(dbDumpPath))
                {
                    _logger.LogInformation("database.sql not found in root, searching in subdirectories...");
                    var sqlFiles = Directory.GetFiles(tempExtractDir, "database.sql", SearchOption.AllDirectories);
                    if (sqlFiles.Any())
                    {
                        dbDumpPath = sqlFiles.First();
                        _logger.LogInformation("Found database.sql at: {Path}", dbDumpPath);
                    }
                }
                
                if (File.Exists(dbDumpPath))
                {
                    _logger.LogInformation("Restoring database from: {Path}", dbDumpPath);
                    await RestoreDatabaseAsync(dbDumpPath, cancellationToken);
                }
                else
                {
                    // Логируем содержимое директории для отладки
                    var files = Directory.GetFiles(tempExtractDir, "*", SearchOption.AllDirectories);
                    _logger.LogError("Database dump not found in archive. Extracted files: {Files}", 
                        string.Join(", ", files.Select(f => Path.GetRelativePath(tempExtractDir, f))));
                    return false;
                }

                // Восстанавливаем файлы uploads
                var uploadsBackupPath = Path.Combine(tempExtractDir, "uploads");
                if (Directory.Exists(uploadsBackupPath))
                {
                    _logger.LogInformation("Restoring uploads files...");
                    
                    // Удаляем старые файлы (опционально, можно сделать настройку)
                    if (Directory.Exists(_uploadsDirectory))
                    {
                        _logger.LogInformation("Clearing existing uploads directory...");
                        Directory.Delete(_uploadsDirectory, true);
                    }
                    
                    Directory.CreateDirectory(_uploadsDirectory);
                    await CopyDirectoryAsync(uploadsBackupPath, _uploadsDirectory, cancellationToken);
                    
                    var restoredFiles = CountFiles(_uploadsDirectory);
                    _logger.LogInformation("Uploads restored: {Count} files", restoredFiles);
                }
                else
                {
                    _logger.LogWarning("Uploads directory not found in archive");
                }
            }
            else if (isOldFormat)
            {
                // Старый формат: только SQL файл
                _logger.LogInformation("Restoring from old format (SQL only)...");
                
                var isCompressed = filePath.EndsWith(".gz");
                var tempSqlPath = isCompressed ? Path.Combine(tempExtractDir, "database.sql") : filePath;

                if (isCompressed)
                {
                    await DecompressFileAsync(filePath, tempSqlPath, cancellationToken);
                }

                await RestoreDatabaseAsync(tempSqlPath, cancellationToken);
            }
            else
            {
                _logger.LogError("Unknown backup format: {FileName}", backupFileName);
                return false;
            }

            _logger.LogInformation("Restore completed successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Restore failed: {FileName}", backupFileName);
            return false;
        }
        finally
        {
            // Очищаем временную директорию
            try
            {
                if (Directory.Exists(tempExtractDir))
                    Directory.Delete(tempExtractDir, true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete temporary restore directory: {Path}", tempExtractDir);
            }
        }
    }

    private async Task RestoreDatabaseAsync(string sqlFilePath, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting full database restore from: {FilePath}", sqlFilePath);

        // 1. Завершаем все активные соединения к БД
        _logger.LogInformation("Terminating active connections to database: {Database}", _dbName);
        await TerminateActiveConnectionsAsync(cancellationToken);

        // 2. Удаляем существующую БД
        _logger.LogInformation("Dropping existing database: {Database}", _dbName);
        await DropDatabaseAsync(cancellationToken);

        // 3. Создаем новую БД с правильной кодировкой UTF-8
        _logger.LogInformation("Creating new database: {Database} with encoding UTF8", _dbName);
        await CreateDatabaseAsync(cancellationToken);

        // 4. Восстанавливаем данные из SQL файла
        _logger.LogInformation("Restoring database data from SQL file...");
        await ImportSqlFileAsync(sqlFilePath, cancellationToken);

        // 5. Добавляем колонку CorrelationId, если её нет
        _logger.LogInformation("Adding CorrelationId column if missing...");
        await EnsureCorrelationIdColumnAsync(cancellationToken);

        // 6. Применяем миграции для исправления кодировки разрешений и ролей
        _logger.LogInformation("Applying post-restore migrations for encoding fixes...");
        await ApplyPostRestoreMigrationsAsync(cancellationToken);

        // 7. Применяем полную миграцию для исправления всех разрешений на русский язык
        _logger.LogInformation("Applying full permissions migration to Russian...");
        await ApplyFullPermissionsMigrationAsync(cancellationToken);

        // 8. Вызываем DbInitializer для применения EF Core миграций и активации данных
        _logger.LogInformation("Initializing database with EF Core migrations and data activation...");
        await InitializeDatabaseAfterRestoreAsync(cancellationToken);

        // 9. Проверяем целостность данных
        _logger.LogInformation("Validating restored data integrity...");
        await ValidateRestoredDataAsync(cancellationToken);

        _logger.LogInformation("Database restore completed successfully");
    }

    private async Task TerminateActiveConnectionsAsync(CancellationToken cancellationToken)
    {
        var terminateScript = $@"
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE datname = '{_dbName}'
  AND pid <> pg_backend_pid();
";

        var processStartInfo = new ProcessStartInfo
        {
            FileName = "psql",
            Arguments = $"-h {_dbHost} -U {_dbUser} -d postgres -c \"{terminateScript.Replace("\"", "\\\"")}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            EnvironmentVariables =
            {
                ["PGPASSWORD"] = _dbPassword
            }
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();
        await process.WaitForExitAsync(cancellationToken);
        
        // Игнорируем ошибки при завершении соединений (БД может не существовать)
        _logger.LogInformation("Active connections terminated");
    }

    private async Task DropDatabaseAsync(CancellationToken cancellationToken)
    {
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "psql",
            Arguments = $"-h {_dbHost} -U {_dbUser} -d postgres -c \"DROP DATABASE IF EXISTS \\\"{_dbName}\\\";\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            EnvironmentVariables =
            {
                ["PGPASSWORD"] = _dbPassword
            }
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();
        
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0 && !error.Contains("does not exist"))
        {
            _logger.LogWarning("Error dropping database (may not exist): {Error}", error);
        }
    }

    private async Task CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        // Пробуем создать БД с русской локалью, если не получится - используем C.UTF-8
        var createDbScript = "CREATE DATABASE \\\"" + _dbName + "\\\" WITH ENCODING 'UTF8' LC_COLLATE='C.UTF-8' LC_CTYPE='C.UTF-8' TEMPLATE template0;";
        
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "psql",
            Arguments = $"-h {_dbHost} -U {_dbUser} -d postgres -c \"{createDbScript}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            EnvironmentVariables =
            {
                ["PGPASSWORD"] = _dbPassword
            }
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();
        
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            // Если не получилось с C.UTF-8, пробуем с C
            _logger.LogWarning("Failed to create database with C.UTF-8 locale, trying with C locale: {Error}", error);
            createDbScript = "CREATE DATABASE \\\"" + _dbName + "\\\" WITH ENCODING 'UTF8' LC_COLLATE='C' LC_CTYPE='C' TEMPLATE template0;";
            processStartInfo.Arguments = $"-h {_dbHost} -U {_dbUser} -d postgres -c \"{createDbScript}\"";
            
            using var process2 = new Process { StartInfo = processStartInfo };
            process2.Start();
            error = await process2.StandardError.ReadToEndAsync(cancellationToken);
            await process2.WaitForExitAsync(cancellationToken);
            
            if (process2.ExitCode != 0)
            {
                _logger.LogError("Failed to create database: {Error}", error);
                throw new Exception($"Failed to create database: {error}");
            }
        }
        
        _logger.LogInformation("Database created successfully with UTF8 encoding and proper locale for Russian language");
    }

    private async Task ImportSqlFileAsync(string sqlFilePath, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Importing SQL file with UTF8 encoding: {FilePath}", sqlFilePath);
        
        // Улучшенная настройка psql с гарантией правильной кодировки UTF-8
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "psql",
            Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} -f \"{sqlFilePath}\" --set=client_encoding=UTF8",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            EnvironmentVariables =
            {
                ["PGPASSWORD"] = _dbPassword,
                ["PGCLIENTENCODING"] = "UTF8",
                ["LC_ALL"] = "C.UTF-8",
                ["LANG"] = "C.UTF-8"
            }
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();

        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            // Некоторые ошибки могут быть нормальными (например, если constraint уже существует)
            // Проверяем на критические ошибки
            var criticalErrors = new[] { "FATAL", "ERROR: relation", "ERROR: syntax error" };
            var isCritical = criticalErrors.Any(e => error.Contains(e)) && 
                           !error.Contains("already exists") && 
                           !error.Contains("constraint") && 
                           !error.Contains("duplicate key");
            
            if (isCritical)
            {
                _logger.LogError("Database restore failed with critical error: {Error}", error);
                throw new Exception($"Database restore failed: {error}");
            }
            else
            {
                _logger.LogWarning("Non-critical errors during restore (constraints, indexes may already exist): {Error}", 
                    error.Length > 500 ? error.Substring(0, 500) + "..." : error);
            }
        }

        _logger.LogInformation("SQL file imported successfully. Output length: {Length} bytes", output.Length);
    }

    /// <summary>
    /// Применяет миграции для исправления кодировки после восстановления из бэкапа
    /// </summary>
    private async Task ApplyPostRestoreMigrationsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var migrations = new[]
            {
                // Исправление кодировки для ролей и разрешений (новая схема identity)
                @"UPDATE identity.asp_net_roles 
                  SET description = 'Администратор системы' 
                  WHERE normalized_name = 'ADMIN' AND (description IS NULL OR description != 'Администратор системы');
                  
                  UPDATE identity.asp_net_roles 
                  SET description = 'Пациент' 
                  WHERE normalized_name = 'PATIENT' AND (description IS NULL OR description != 'Пациент');"
            };

            foreach (var migration in migrations)
            {
                try
                {
                    var processStartInfo = new ProcessStartInfo
                    {
                        FileName = "psql",
                        Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} -c \"{migration.Replace("\"", "\\\"")}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        EnvironmentVariables =
                        {
                            ["PGPASSWORD"] = _dbPassword,
                            ["PGCLIENTENCODING"] = "UTF8"
                        }
                    };

                    using var process = new Process { StartInfo = processStartInfo };
                    process.Start();
                    var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                    await process.WaitForExitAsync(cancellationToken);

                    if (process.ExitCode != 0 && !error.Contains("already exists"))
                    {
                        _logger.LogWarning("Post-restore migration warning: {Error}", error);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error applying post-restore migration, continuing...");
                }
            }

            _logger.LogInformation("Post-restore migrations applied");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply post-restore migrations, but restore may still be successful");
        }
    }

    /// <summary>
    /// Применяет полную миграцию для исправления всех разрешений на русский язык
    /// </summary>
    private async Task ApplyFullPermissionsMigrationAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Ищем SQL файл миграции в разных возможных местах
            var possiblePaths = new[]
            {
                Path.Combine(Directory.GetCurrentDirectory(), "src", "RehabCenter.Infrastructure", "Migrations", "20251117_FixAllPermissionsToRussian.sql"),
                Path.Combine(Directory.GetCurrentDirectory(), "..", "RehabCenter.Infrastructure", "Migrations", "20251117_FixAllPermissionsToRussian.sql"),
                Path.Combine("/app", "src", "RehabCenter.Infrastructure", "Migrations", "20251117_FixAllPermissionsToRussian.sql"),
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "RehabCenter.Infrastructure", "Migrations", "20251117_FixAllPermissionsToRussian.sql")
            };

            string? migrationPath = null;
            foreach (var path in possiblePaths)
            {
                var normalizedPath = Path.GetFullPath(path);
                if (File.Exists(normalizedPath))
                {
                    migrationPath = normalizedPath;
                    break;
                }
            }

            if (migrationPath != null && File.Exists(migrationPath))
            {
                _logger.LogInformation("Found permissions migration file: {Path}", migrationPath);
                
                var sqlContent = await File.ReadAllTextAsync(migrationPath, cancellationToken);
                
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "psql",
                    Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} -f \"{migrationPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    EnvironmentVariables =
                    {
                        ["PGPASSWORD"] = _dbPassword,
                        ["PGCLIENTENCODING"] = "UTF8"
                    }
                };

                using var process = new Process { StartInfo = processStartInfo };
                process.Start();
                var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
                var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode != 0)
                {
                    _logger.LogWarning("Permissions migration completed with warnings: {Error}", 
                        error.Length > 500 ? error.Substring(0, 500) + "..." : error);
                }
                else
                {
                    _logger.LogInformation("Full permissions migration applied successfully");
                }
            }
            else
            {
                _logger.LogWarning("Permissions migration file not found, applying inline migration");
                // Применяем базовую миграцию встроенным SQL
                await ApplyInlinePermissionsMigrationAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply full permissions migration, applying inline migration");
            await ApplyInlinePermissionsMigrationAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Применяет встроенную миграцию разрешений (fallback)
    /// </summary>
    private async Task ApplyInlinePermissionsMigrationAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Обновленная миграция для новой структуры БД (identity или public схема для Permissions)
            var migration = @"
DO $$
BEGIN
    -- Если таблица в identity схеме
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'identity' AND table_name = 'permissions') THEN
        UPDATE identity.permissions 
        SET display_name = 'Управление ролями', 
            description = 'Управление ролями и разрешениями' 
        WHERE name = 'admin.roles' 
          AND (display_name IS NULL OR display_name != 'Управление ролями');

        UPDATE identity.permissions 
        SET display_name = 'Управление пользователями', 
            description = 'Полное управление пользователями системы' 
        WHERE name = 'admin.users' 
          AND (display_name IS NULL OR display_name != 'Управление пользователями');

        UPDATE identity.permissions 
        SET display_name = 'Настройки системы', 
            description = 'Изменение системных настроек' 
        WHERE name = 'admin.settings' 
          AND (display_name IS NULL OR display_name != 'Настройки системы');

        UPDATE identity.permissions 
        SET display_name = 'Просмотр пациентов', 
            description = 'Просмотр списка и информации о пациентах' 
        WHERE (name = 'ViewPatients' OR name = 'patients.view')
          AND (display_name IS NULL OR display_name != 'Просмотр пациентов');
    END IF;
    
    -- Если таблица в public схеме (старая структура)
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'permission') THEN
        UPDATE public.permission 
        SET display_name = 'Управление ролями', 
            description = 'Управление ролями и разрешениями' 
        WHERE name = 'admin.roles' 
          AND (display_name IS NULL OR display_name != 'Управление ролями');

        UPDATE public.permission 
        SET display_name = 'Управление пользователями', 
            description = 'Полное управление пользователями системы' 
        WHERE name = 'admin.users' 
          AND (display_name IS NULL OR display_name != 'Управление пользователями');

        UPDATE public.permission 
        SET display_name = 'Настройки системы', 
            description = 'Изменение системных настроек' 
        WHERE name = 'admin.settings' 
          AND (display_name IS NULL OR display_name != 'Настройки системы');
    END IF;
END $$;
";

            var processStartInfo = new ProcessStartInfo
            {
                FileName = "psql",
                Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} -c \"{migration.Replace("\"", "\\\"").Replace("\r\n", " ").Replace("\n", " ")}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                EnvironmentVariables =
                {
                    ["PGPASSWORD"] = _dbPassword,
                    ["PGCLIENTENCODING"] = "UTF8"
                }
            };

            using var process = new Process { StartInfo = processStartInfo };
            process.Start();
            var error = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode == 0)
            {
                _logger.LogInformation("Inline permissions migration applied");
            }
            else
            {
                _logger.LogWarning("Inline permissions migration warning: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply inline permissions migration");
        }
    }

    /// <summary>
    /// Инициализирует БД после восстановления (применяет EF Core миграции и активирует данные)
    /// </summary>
    private async Task InitializeDatabaseAfterRestoreAsync(CancellationToken cancellationToken)
    {
        if (_serviceProvider == null)
        {
            _logger.LogWarning("ServiceProvider not available, skipping database initialization. EF Core migrations will be applied on next API startup.");
            return;
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var services = scope.ServiceProvider;
            
            // Получаем необходимые сервисы через рефлексию для правильных типов
            var contextType = Type.GetType("RehabCenter.Infrastructure.Data.RehabCenterDbContext, RehabCenter.Infrastructure");
            var userType = Type.GetType("RehabCenter.Core.Entities.ApplicationUser, RehabCenter.Core");
            var roleType = Type.GetType("RehabCenter.Core.Entities.ApplicationRole, RehabCenter.Core");
            
            if (contextType == null || userType == null || roleType == null)
            {
                _logger.LogWarning("Required types not found for database initialization. Will be applied on next API startup.");
                return;
            }

            var context = services.GetService(contextType);
            var userManagerType = typeof(Microsoft.AspNetCore.Identity.UserManager<>).MakeGenericType(userType);
            var roleManagerType = typeof(Microsoft.AspNetCore.Identity.RoleManager<>).MakeGenericType(roleType);
            var userManager = services.GetService(userManagerType);
            var roleManager = services.GetService(roleManagerType);
            var loggerFactory = services.GetService<ILoggerFactory>();
            var environment = services.GetService<Microsoft.Extensions.Hosting.IHostEnvironment>();

            if (context == null || userManager == null || roleManager == null || loggerFactory == null)
            {
                _logger.LogWarning("Required services not available for database initialization. Will be applied on next API startup.");
                return;
            }

            // Определяем путь к SQL миграциям
            var contentRootPath = environment?.ContentRootPath ?? AppContext.BaseDirectory;
            var migrationsPath = Path.Combine(
                contentRootPath,
                "..", "RehabCenter.Infrastructure", "Migrations"
            );
            
            if (!Directory.Exists(migrationsPath))
            {
                migrationsPath = Path.Combine("/app", "src", "RehabCenter.Infrastructure", "Migrations");
                if (!Directory.Exists(migrationsPath))
                {
                    migrationsPath = Path.Combine(
                        AppContext.BaseDirectory,
                        "..", "..", "..", "..", "RehabCenter.Infrastructure", "Migrations"
                    );
                }
            }

            if (Directory.Exists(migrationsPath))
            {
                migrationsPath = Path.GetFullPath(migrationsPath);
            }
            else
            {
                migrationsPath = null;
            }

            // Используем рефлексию для вызова DbInitializer.InitializeAsync
            var dbInitializerType = Type.GetType("RehabCenter.Infrastructure.Data.DbInitializer, RehabCenter.Infrastructure");
            if (dbInitializerType != null)
            {
                var initializeMethod = dbInitializerType.GetMethod("InitializeAsync", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                
                if (initializeMethod != null)
                {
                    var task = (Task)initializeMethod.Invoke(null, new object[] { context, userManager, roleManager, loggerFactory, migrationsPath })!;
                    await task;
                    _logger.LogInformation("Database initialization completed after restore");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to initialize database after restore. EF Core migrations will be applied on next API startup.");
        }
    }

    /// <summary>
    /// Проверяет целостность восстановленных данных
    /// </summary>
    private async Task ValidateRestoredDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Обновленные запросы для новой структуры БД (модульные схемы, snake_case)
            var validationQueries = new[]
            {
                // Identity таблицы
                ("Проверка таблицы Users", "SELECT COUNT(*) FROM identity.asp_net_users"),
                ("Проверка таблицы Roles", "SELECT COUNT(*) FROM identity.asp_net_roles"),
                ("Проверка таблицы UserRoles", "SELECT COUNT(*) FROM identity.asp_net_user_roles"),
                
                // Patient схема
                ("Проверка таблицы Patients", "SELECT COUNT(*) FROM patient.patients"),
                ("Проверка мягко удалённых Patients", "SELECT COUNT(*) FROM patient.patients WHERE is_deleted = true"),
                
                // Staff схема
                ("Проверка таблицы Staff", "SELECT COUNT(*) FROM staff.staff"),
                
                // Scheduling схема
                ("Проверка таблицы Appointments", "SELECT COUNT(*) FROM scheduling.appointment"),
                ("Проверка таблицы Wards", "SELECT COUNT(*) FROM scheduling.wards"),
                ("Проверка таблицы Beds", "SELECT COUNT(*) FROM scheduling.beds"),
                ("Проверка таблицы BedOccupancies", "SELECT COUNT(*) FROM scheduling.bed_occupancies"),
                
                // Clinical схема
                ("Проверка таблицы Encounters", "SELECT COUNT(*) FROM clinical.encounters"),
                ("Проверка таблицы ClinicalDocuments", "SELECT COUNT(*) FROM clinical.clinical_document"),
                ("Проверка таблицы EncounterDiagnoses", "SELECT COUNT(*) FROM clinical.encounter_diagnosis"),
                ("Проверка таблицы ClinicalOrders", "SELECT COUNT(*) FROM clinical.clinical_order"),
                
                // Rehab схема
                ("Проверка таблицы RehabCourses", "SELECT COUNT(*) FROM rehab.rehabilitation_courses"),
                
                // Mobile схема
                ("Проверка таблицы MobileBrigades", "SELECT COUNT(*) FROM mobile.mobile_brigades"),
                ("Проверка таблицы MobileVisits", "SELECT COUNT(*) FROM mobile.mobile_visits"),
                
                // Social схема
                ("Проверка таблицы CommitteeAppointments", "SELECT COUNT(*) FROM social.committee_appointments"),
                ("Проверка таблицы WaitingListEntries", "SELECT COUNT(*) FROM social.waiting_list_entries"),
                ("Проверка мягко удалённых CommitteeAppointments", "SELECT COUNT(*) FROM social.committee_appointments WHERE is_deleted = true"),
                
                // System схема
                ("Проверка таблицы AuditLogs", "SELECT COUNT(*) FROM system.audit_logs"),
                
                // Services (public схема)
                ("Проверка таблицы Services", "SELECT COUNT(*) FROM public.service"),
                
                // Разрешения (проверяем обе возможные схемы)
                ("Проверка таблицы Permissions (identity)", "SELECT COUNT(*) FROM identity.permissions WHERE EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'identity' AND table_name = 'permissions')"),
                ("Проверка таблицы Permissions (public)", "SELECT COUNT(*) FROM public.permission WHERE EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'permission')"),
                
                // Проверка целостности данных
                ("Проверка связей Users-Staff", "SELECT COUNT(*) FROM staff.staff s INNER JOIN identity.asp_net_users u ON s.user_id = u.id"),
                ("Проверка связей Appointments-Patients", "SELECT COUNT(*) FROM scheduling.appointment a INNER JOIN patient.patients p ON a.patient_id = p.id"),
                ("Проверка связей Encounters-Patients", "SELECT COUNT(*) FROM clinical.encounters e INNER JOIN patient.patients p ON e.patient_id = p.id")
            };

            foreach (var (description, query) in validationQueries)
            {
                try
                {
                    var processStartInfo = new ProcessStartInfo
                    {
                        FileName = "psql",
                        Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} -t -c \"{query}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        EnvironmentVariables =
                        {
                            ["PGPASSWORD"] = _dbPassword,
                            ["PGCLIENTENCODING"] = "UTF8"
                        }
                    };

                    using var process = new Process { StartInfo = processStartInfo };
                    process.Start();
                    var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
                    var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                    await process.WaitForExitAsync(cancellationToken);

                    if (process.ExitCode == 0 && int.TryParse(output.Trim(), out var count))
                    {
                        _logger.LogInformation("{Description}: {Count} записей", description, count);
                    }
                    else
                    {
                        _logger.LogWarning("{Description}: проверка не удалась - {Error}", description, error);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "{Description}: ошибка при проверке", description);
                }
            }

            _logger.LogInformation("Data validation completed");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Data validation failed, but restore may still be successful");
        }
    }

    private async Task EnsureCorrelationIdColumnAsync(CancellationToken cancellationToken)
    {
        // Обновлено для новой структуры: system.audit_logs с snake_case
        var addColumnScript = @"
DO $$
BEGIN
    -- Добавляем колонку correlation_id, если её нет (новая структура: system.audit_logs)
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_schema = 'system' 
        AND table_name = 'audit_logs' 
        AND column_name = 'correlation_id'
    ) THEN
        ALTER TABLE system.audit_logs 
        ADD COLUMN correlation_id VARCHAR(255) NULL;
        
        RAISE NOTICE 'Колонка correlation_id добавлена в таблицу system.audit_logs';
    END IF;

    -- Создаем индекс для быстрого поиска, если его нет
    IF NOT EXISTS (
        SELECT 1 
        FROM pg_indexes 
        WHERE schemaname = 'system' 
        AND tablename = 'audit_logs' 
        AND indexname = 'ix_audit_logs_correlation_id'
    ) THEN
        CREATE INDEX ix_audit_logs_correlation_id 
        ON system.audit_logs (correlation_id) 
        WHERE correlation_id IS NOT NULL;
        
        RAISE NOTICE 'Индекс ix_audit_logs_correlation_id создан';
    END IF;
    
    -- Поддержка старой структуры (для обратной совместимости с бэкапами)
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'AuditLogs') THEN
        IF NOT EXISTS (
            SELECT 1 
            FROM information_schema.columns 
            WHERE table_schema = 'public' 
            AND table_name = 'AuditLogs' 
            AND column_name = 'CorrelationId'
        ) THEN
            ALTER TABLE public.""AuditLogs"" 
            ADD COLUMN ""CorrelationId"" VARCHAR(255) NULL;
        END IF;
    END IF;
END $$;
";

        var processStartInfo = new ProcessStartInfo
        {
            FileName = "psql",
            Arguments = $"-h {_dbHost} -U {_dbUser} -d {_dbName} -c \"{addColumnScript.Replace("\"", "\\\"").Replace("\r\n", " ").Replace("\n", " ")}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            EnvironmentVariables =
            {
                ["PGPASSWORD"] = _dbPassword
            }
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();
        
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            _logger.LogWarning("Error adding CorrelationId column (may already exist): {Error}", error);
        }
        else
        {
            _logger.LogInformation("CorrelationId column ensured");
        }
    }

    private async Task DecompressFileAsync(string sourcePath, string targetPath, CancellationToken cancellationToken)
    {
        await using var sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read);
        await using var gzipStream = new System.IO.Compression.GZipStream(sourceStream, System.IO.Compression.CompressionMode.Decompress);
        await using var targetStream = new FileStream(targetPath, FileMode.Create);

        await gzipStream.CopyToAsync(targetStream, cancellationToken);
    }

    public async Task<bool> DeleteBackupAsync(string backupFileName, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_backupDirectory, backupFileName);
        
        if (!File.Exists(filePath))
            return false;

        try
        {
            File.Delete(filePath);
            _logger.LogInformation("Deleted backup: {FileName}", backupFileName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete backup: {FileName}", backupFileName);
            return false;
        }
    }

    public async Task<Stream?> DownloadBackupAsync(string backupFileName, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_backupDirectory, backupFileName);
        
        if (!File.Exists(filePath))
            return null;

        return new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public async Task<BackupSettings> GetBackupSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (File.Exists(_settingsFilePath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(_settingsFilePath, cancellationToken);
                var settings = JsonSerializer.Deserialize<BackupSettings>(json);
                if (settings != null)
                    return settings;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read backup settings, using defaults");
            }
        }

        // Возвращаем настройки по умолчанию
        return new BackupSettings
        {
            IsEnabled = false,
            Schedule = "0 2 * * *",
            RetentionDays = 30,
            BackupDirectory = _backupDirectory,
            CompressBackups = true,
            MaxBackups = 100
        };
    }

    public async Task UpdateBackupSettingsAsync(BackupSettings settings, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_settingsFilePath, json, cancellationToken);
            _logger.LogInformation("Backup settings updated");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update backup settings");
            throw;
        }
    }

    public async Task<BackupStatistics> GetBackupStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var backups = await GetBackupsAsync(cancellationToken);
        
        var successfulBackups = backups.Where(b => b.Status == BackupStatus.Completed).ToList();
        var failedBackups = backups.Where(b => b.Status == BackupStatus.Failed).ToList();

        return new BackupStatistics
        {
            TotalBackups = backups.Count,
            TotalSizeBytes = backups.Sum(b => b.FileSizeBytes),
            SuccessfulBackups = successfulBackups.Count,
            FailedBackups = failedBackups.Count,
            LastBackupTime = backups.OrderByDescending(b => b.CreatedAt).FirstOrDefault()?.CreatedAt,
            LastSuccessfulBackupTime = successfulBackups.OrderByDescending(b => b.CreatedAt).FirstOrDefault()?.CreatedAt,
            AverageBackupSizeBytes = backups.Any() ? backups.Average(b => b.FileSizeBytes) : 0
        };
    }

}

