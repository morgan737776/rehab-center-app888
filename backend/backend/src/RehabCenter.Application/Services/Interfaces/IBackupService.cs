namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для управления резервным копированием базы данных
/// </summary>
public interface IBackupService
{
    /// <summary>
    /// Создать резервную копию базы данных
    /// </summary>
    Task<BackupInfo> CreateBackupAsync(string? description = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить список всех резервных копий
    /// </summary>
    Task<List<BackupInfo>> GetBackupsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить информацию о конкретной резервной копии
    /// </summary>
    Task<BackupInfo?> GetBackupInfoAsync(string backupFileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Восстановить базу данных из резервной копии
    /// </summary>
    Task<bool> RestoreBackupAsync(string backupFileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удалить резервную копию
    /// </summary>
    Task<bool> DeleteBackupAsync(string backupFileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Скачать резервную копию
    /// </summary>
    Task<Stream?> DownloadBackupAsync(string backupFileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить настройки автоматического резервного копирования
    /// </summary>
    Task<BackupSettings> GetBackupSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновить настройки автоматического резервного копирования
    /// </summary>
    Task UpdateBackupSettingsAsync(BackupSettings settings, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить статистику резервного копирования
    /// </summary>
    Task<BackupStatistics> GetBackupStatisticsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Информация о резервной копии
/// </summary>
public class BackupInfo
{
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Description { get; set; }
    public BackupStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Статус резервной копии
/// </summary>
public enum BackupStatus
{
    InProgress,
    Completed,
    Failed,
    Restoring
}

/// <summary>
/// Настройки автоматического резервного копирования
/// </summary>
public class BackupSettings
{
    public bool IsEnabled { get; set; }
    public string Schedule { get; set; } = "0 2 * * *"; // Каждый день в 2:00
    public int RetentionDays { get; set; } = 30;
    public string BackupDirectory { get; set; } = "/backups";
    public bool CompressBackups { get; set; } = true;
    public int MaxBackups { get; set; } = 100;
    public DateTime? LastBackupTime { get; set; }
    public DateTime? NextBackupTime { get; set; }
}

/// <summary>
/// Статистика резервного копирования
/// </summary>
public class BackupStatistics
{
    public int TotalBackups { get; set; }
    public long TotalSizeBytes { get; set; }
    public int SuccessfulBackups { get; set; }
    public int FailedBackups { get; set; }
    public DateTime? LastBackupTime { get; set; }
    public DateTime? LastSuccessfulBackupTime { get; set; }
    public double AverageBackupSizeBytes { get; set; }
    public TimeSpan? AverageBackupDuration { get; set; }
}

