using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Text.RegularExpressions;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Сервис для автоматического применения SQL миграций
/// </summary>
public class SqlMigrationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SqlMigrationService> _logger;
    private readonly string _migrationsPath;

    public SqlMigrationService(
        RehabCenterDbContext context,
        ILogger<SqlMigrationService> logger,
        string migrationsPath)
    {
        _context = context;
        _logger = logger;
        _migrationsPath = migrationsPath;
    }

    /// <summary>
    /// Применяет все непримененные SQL миграции в хронологическом порядке
    /// </summary>
    public async Task ApplyPendingMigrationsAsync()
    {
        try
        {
            // Создаем таблицу для отслеживания примененных миграций
            await EnsureMigrationTrackingTableAsync();

            // Получаем список всех SQL файлов миграций
            var migrationFiles = GetMigrationFiles();
            
            if (!migrationFiles.Any())
            {
                _logger.LogInformation("SQL миграции не найдены в {Path}", _migrationsPath);
                return;
            }

            // Получаем список уже примененных миграций
            var appliedMigrations = await GetAppliedMigrationsAsync();

            // Фильтруем непримененные миграции и сортируем по дате
            var pendingMigrations = migrationFiles
                .Where(f => !appliedMigrations.Contains(Path.GetFileNameWithoutExtension(f)))
                .OrderBy(f => ExtractDateFromFileName(f))
                .ToList();

            if (!pendingMigrations.Any())
            {
                _logger.LogInformation("Все SQL миграции уже применены");
                return;
            }

            _logger.LogInformation("Найдено {Count} непримененных SQL миграций", pendingMigrations.Count);

            // Применяем каждую миграцию
            foreach (var migrationFile in pendingMigrations)
            {
                await ApplyMigrationAsync(migrationFile);
            }

            _logger.LogInformation("✅ Все SQL миграции успешно применены");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Ошибка при применении SQL миграций");
            throw;
        }
    }

    /// <summary>
    /// Создает таблицу для отслеживания примененных миграций
    /// </summary>
    private async Task EnsureMigrationTrackingTableAsync()
    {
        const string createTableSql = @"
            CREATE TABLE IF NOT EXISTS ""__SqlMigrationsHistory"" (
                ""MigrationId"" VARCHAR(255) PRIMARY KEY,
                ""AppliedAt"" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC')
            );
        ";

        try
        {
            await _context.Database.ExecuteSqlRawAsync(createTableSql);
            _logger.LogDebug("Таблица отслеживания SQL миграций создана/проверена");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании таблицы отслеживания миграций");
            throw;
        }
    }

    /// <summary>
    /// Получает список примененных миграций из БД
    /// </summary>
    private async Task<HashSet<string>> GetAppliedMigrationsAsync()
    {
        try
        {
            // Получаем список примененных миграций через raw SQL
            var connection = _context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
            {
                await connection.OpenAsync();
            }
            
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = @"SELECT ""MigrationId"" FROM ""__SqlMigrationsHistory""";
                
                var appliedMigrations = new HashSet<string>();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    appliedMigrations.Add(reader.GetString(0));
                }
                
                return appliedMigrations;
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
            _logger.LogWarning(ex, "Не удалось получить список примененных миграций, предполагаем что таблица не существует");
            return new HashSet<string>();
        }
    }

    /// <summary>
    /// Получает список всех SQL файлов миграций
    /// </summary>
    private List<string> GetMigrationFiles()
    {
        if (!Directory.Exists(_migrationsPath))
        {
            _logger.LogWarning("Директория миграций не найдена: {Path}", _migrationsPath);
            return new List<string>();
        }

        return Directory
            .GetFiles(_migrationsPath, "*.sql")
            .Where(f => IsValidMigrationFile(Path.GetFileName(f)))
            .ToList();
    }

    /// <summary>
    /// Проверяет, является ли файл валидной миграцией (начинается с даты)
    /// </summary>
    private bool IsValidMigrationFile(string fileName)
    {
        // Миграции должны начинаться с даты в формате YYYYMMDD или YYYYMMDDHHMMSS
        var pattern = @"^\d{8}(_\d{6})?_.+\.sql$";
        return Regex.IsMatch(fileName, pattern);
    }

    /// <summary>
    /// Извлекает дату из имени файла для сортировки
    /// </summary>
    private DateTime ExtractDateFromFileName(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var match = Regex.Match(fileName, @"^(\d{8})(_(\d{6}))?");
        
        if (match.Success)
        {
            var datePart = match.Groups[1].Value; // YYYYMMDD
            var timePart = match.Groups[3].Value; // HHMMSS (опционально)

            if (DateTime.TryParseExact(
                datePart,
                "yyyyMMdd",
                null,
                System.Globalization.DateTimeStyles.None,
                out var date))
            {
                if (!string.IsNullOrEmpty(timePart) &&
                    int.TryParse(timePart, out var timeInt))
                {
                    var hours = timeInt / 10000;
                    var minutes = (timeInt / 100) % 100;
                    var seconds = timeInt % 100;
                    date = date.AddHours(hours).AddMinutes(minutes).AddSeconds(seconds);
                }
                return date;
            }
        }

        // Если не удалось распарсить, возвращаем минимальную дату (применится последним)
        return DateTime.MinValue;
    }

    /// <summary>
    /// Применяет одну миграцию
    /// </summary>
    private async Task ApplyMigrationAsync(string migrationFile)
    {
        var migrationId = Path.GetFileNameWithoutExtension(migrationFile);
        _logger.LogInformation("Применение SQL миграции: {MigrationId}", migrationId);

        try
        {
            // Читаем содержимое файла
            var sqlContent = await File.ReadAllTextAsync(migrationFile);

            if (string.IsNullOrWhiteSpace(sqlContent))
            {
                _logger.LogWarning("Миграция {MigrationId} пуста, пропускаем", migrationId);
                await MarkMigrationAsAppliedAsync(migrationId);
                return;
            }

            // Выполняем SQL в транзакции с IsolationLevel.ReadCommitted
            // PostgreSQL может выполнить весь скрипт целиком
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            try
            {
                // Обрабатываем SQL для добавления IF NOT EXISTS где необходимо
                var processedSql = ProcessSqlForIdempotency(sqlContent);
                
                // Выполняем весь SQL файл целиком
                // EF Core ExecuteSqlRawAsync поддерживает многострочные скрипты
                await _context.Database.ExecuteSqlRawAsync(processedSql);

                // Отмечаем миграцию как примененную
                await MarkMigrationAsAppliedAsync(migrationId);

                await transaction.CommitAsync();
                _logger.LogInformation("✅ Миграция {MigrationId} успешно применена", migrationId);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "❌ Ошибка при применении миграции {MigrationId}: {Error}", migrationId, ex.Message);
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Критическая ошибка при применении миграции {MigrationId}", migrationId);
            throw;
        }
    }

    /// <summary>
    /// Отмечает миграцию как примененную
    /// </summary>
    private async Task MarkMigrationAsAppliedAsync(string migrationId)
    {
        // Используем интерполяцию строк для параметризованного запроса (защита от SQL Injection)
        // EF Core автоматически преобразует $"" в FormattableString и параметризует запрос
        // Нельзя присваивать в переменную, нужно передавать напрямую
        await _context.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ""__SqlMigrationsHistory"" (""MigrationId"", ""AppliedAt"")
            VALUES ({migrationId}::text, NOW() AT TIME ZONE 'UTC')
            ON CONFLICT (""MigrationId"") DO NOTHING;
        ");
    }

    /// <summary>
    /// Обрабатывает SQL для идемпотентности - добавляет IF NOT EXISTS где необходимо
    /// </summary>
    private string ProcessSqlForIdempotency(string sql)
    {
        // Если SQL уже содержит IF NOT EXISTS, не обрабатываем
        if (sql.Contains("IF NOT EXISTS", StringComparison.OrdinalIgnoreCase))
        {
            return sql;
        }

        // Обрабатываем CREATE TABLE без IF NOT EXISTS
        // Поддерживаем как кавычки, так и без них: "TableName" или TableName
        var processed = System.Text.RegularExpressions.Regex.Replace(
            sql,
            @"CREATE TABLE\s+(""([^""]+)""|(\w+))\s*\(",
            match => {
                var tableName = match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value;
                return $"CREATE TABLE IF NOT EXISTS \"{tableName}\" (";
            },
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Обрабатываем CREATE INDEX без IF NOT EXISTS
        processed = System.Text.RegularExpressions.Regex.Replace(
            processed,
            @"CREATE\s+(UNIQUE\s+)?INDEX\s+(""([^""]+)""|(\w+))\s+ON",
            match => {
                var indexName = match.Groups[3].Success ? match.Groups[3].Value : match.Groups[4].Value;
                var unique = match.Groups[1].Success ? "UNIQUE " : "";
                return $"CREATE {unique}INDEX IF NOT EXISTS \"{indexName}\" ON";
            },
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Обрабатываем ALTER TABLE ADD COLUMN без IF NOT EXISTS
        processed = System.Text.RegularExpressions.Regex.Replace(
            processed,
            @"ALTER TABLE\s+(""([^""]+)""|(\w+))\s+ADD COLUMN\s+(""([^""]+)""|(\w+))",
            match => {
                var tableName = match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value;
                var columnName = match.Groups[5].Success ? match.Groups[5].Value : match.Groups[6].Value;
                return $"ALTER TABLE \"{tableName}\" ADD COLUMN IF NOT EXISTS \"{columnName}\"";
            },
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        return processed;
    }
}

