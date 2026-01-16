using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;
using Npgsql;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для автоматического управления партициями таблицы AuditLogs
/// Обеспечивает создание партиций для текущего и следующего месяца
/// Соответствие FZ-152: хранение логов 5 лет (1825 дней)
/// </summary>
public class AuditPartitionManagementService
{
    private readonly RehabCenterDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuditPartitionManagementService> _logger;

    public AuditPartitionManagementService(
        RehabCenterDbContext context,
        IConfiguration configuration,
        ILogger<AuditPartitionManagementService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Проверяет и создает необходимые партиции для текущего и следующего месяца
    /// Вызывается при старте приложения
    /// </summary>
    public async Task EnsurePartitionsExistAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Проверка партиций таблицы AuditLogs...");

            var now = DateTime.UtcNow;
            var currentMonth = new DateTime(now.Year, now.Month, 1);
            var nextMonth = currentMonth.AddMonths(1);

            // Создаем партиции для текущего и следующего месяца
            await CreatePartitionIfNotExistsAsync(currentMonth, cancellationToken);
            await CreatePartitionIfNotExistsAsync(nextMonth, cancellationToken);

            _logger.LogInformation("✅ Проверка партиций завершена");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке партиций AuditLogs");
            throw;
        }
    }

    /// <summary>
    /// Создает партицию для указанного месяца, если она не существует
    /// </summary>
    private async Task CreatePartitionIfNotExistsAsync(DateTime month, CancellationToken cancellationToken)
    {
        var partitionName = GetPartitionName(month);
        var startDate = new DateTime(month.Year, month.Month, 1);
        var endDate = startDate.AddMonths(1);

        try
        {
            // Проверяем, существует ли партиция
            var connection = _context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
            {
                await connection.OpenAsync(cancellationToken);
            }

            try
            {
                using var checkCommand = connection.CreateCommand();
                checkCommand.CommandText = @"
                    SELECT EXISTS (
                        SELECT 1 
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE n.nspname = 'system' 
                        AND c.relname = @partitionName
                    )";
                
                var param = checkCommand.CreateParameter();
                param.ParameterName = "@partitionName";
                param.Value = partitionName;
                checkCommand.Parameters.Add(param);

                var exists = (bool)(await checkCommand.ExecuteScalarAsync(cancellationToken) ?? false);

                if (!exists)
                {
                // Создаем партицию через SQL функцию или напрямую
                using var createCommand = connection.CreateCommand();
                createCommand.CommandText = $@"
                    CREATE TABLE IF NOT EXISTS system.""{partitionName}"" 
                    PARTITION OF system.""audit_logs""
                    FOR VALUES FROM ('{startDate:yyyy-MM-dd}') TO ('{endDate:yyyy-MM-dd}');
                ";

                await createCommand.ExecuteNonQueryAsync(cancellationToken);
                    _logger.LogInformation("✅ Создана партиция: {PartitionName} ({StartDate} - {EndDate})", 
                        partitionName, startDate.ToString("yyyy-MM-dd"), endDate.ToString("yyyy-MM-dd"));
                }
                else
                {
                    _logger.LogDebug("Партиция {PartitionName} уже существует", partitionName);
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch (PostgresException ex) when (ex.SqlState == "42P07") // duplicate_table
        {
            _logger.LogDebug("Партиция {PartitionName} уже существует (PostgreSQL)", partitionName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании партиции {PartitionName}", partitionName);
            throw;
        }
    }

    /// <summary>
    /// Генерирует имя партиции в формате: audit_logs_y2025m01
    /// </summary>
    private string GetPartitionName(DateTime month)
    {
        return $"audit_logs_y{month:yyyy}m{month:MM}";
    }

    /// <summary>
    /// Удаляет старые партиции (старше периода хранения)
    /// </summary>
    public async Task DropOldPartitionsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var retentionDays = _configuration.GetValue<int>("Audit:RetentionDays", 1825);
            var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
            var cutoffMonth = new DateTime(cutoffDate.Year, cutoffDate.Month, 1);

            _logger.LogInformation("Поиск партиций старше {CutoffDate} для удаления...", cutoffDate);

            var connection = _context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
            {
                await connection.OpenAsync(cancellationToken);
            }

            try
            {
                // Получаем список всех партиций
                using var listCommand = connection.CreateCommand();
                listCommand.CommandText = @"
                    SELECT tablename 
                    FROM pg_tables 
                    WHERE schemaname = 'system' 
                    AND tablename LIKE 'audit_logs_y%m%'
                    AND tablename ~ '^audit_logs_y\d{4}m\d{2}$'
                    ORDER BY tablename;
                ";

                var partitions = new List<string>();
                using var reader = await listCommand.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var tableName = reader.GetString(0);
                    partitions.Add(tableName);
                }

                // Удаляем старые партиции
                int droppedCount = 0;
                foreach (var partitionName in partitions)
                {
                    var partitionDate = ParsePartitionDate(partitionName);
                    if (partitionDate.HasValue && partitionDate.Value < cutoffMonth)
                    {
                        using var dropCommand = connection.CreateCommand();
                        dropCommand.CommandText = $@"DROP TABLE IF EXISTS ""{partitionName}"" CASCADE;";
                        await dropCommand.ExecuteNonQueryAsync(cancellationToken);
                        droppedCount++;
                        _logger.LogInformation("🗑️ Удалена старая партиция: {PartitionName} ({Date})", 
                            partitionName, partitionDate.Value.ToString("yyyy-MM"));
                    }
                }

                if (droppedCount > 0)
                {
                    _logger.LogInformation("✅ Удалено {Count} старых партиций", droppedCount);
                }
                else
                {
                    _logger.LogInformation("✅ Старые партиции не найдены");
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении старых партиций");
            throw;
        }
    }

    /// <summary>
    /// Парсит дату из имени партиции
    /// </summary>
    private DateTime? ParsePartitionDate(string partitionName)
    {
        try
        {
            // Формат: audit_logs_y2025m01
            var match = System.Text.RegularExpressions.Regex.Match(partitionName, @"audit_logs_y(\d{4})m(\d{2})");
            if (match.Success)
            {
                var year = int.Parse(match.Groups[1].Value);
                var month = int.Parse(match.Groups[2].Value);
                return new DateTime(year, month, 1);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось распарсить дату из имени партиции: {PartitionName}", partitionName);
        }

        return null;
    }
}


