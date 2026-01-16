using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data; // Для IAuditRepository
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для централизованного логирования аудита
/// Использует асинхронную очередь для сохранения логов (не блокирует транзакции)
/// </summary>
public class AuditService : IAuditService
{
    private readonly IAuditRepository _auditRepository;
    private readonly IAuditLogQueue? _auditLogQueue;
    private readonly ILogger<AuditService> _logger;
    private readonly IConfiguration? _configuration;
    private readonly int _defaultRetentionDays;

    public AuditService(
        IAuditRepository auditRepository,
        ILogger<AuditService> logger,
        IConfiguration? configuration = null,
        IAuditLogQueue? auditLogQueue = null)
    {
        _auditRepository = auditRepository;
        _logger = logger;
        _configuration = configuration;
        _auditLogQueue = auditLogQueue;
        _defaultRetentionDays = _configuration?.GetValue<int>("Audit:RetentionDays", 1825) ?? 1825; // 5 years default
    }

    public async Task LogActionAsync(
        string userId,
        string action,
        string entityType,
        string? entityId = null,
        string? description = null,
        string? ipAddress = null,
        string? userAgent = null,
        Dictionary<string, object>? changes = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var auditLog = new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Timestamp = DateTime.UtcNow,
                IpAddress = ipAddress,
                CorrelationId = correlationId,
                ChangesJson = changes != null ? JsonSerializer.Serialize(changes) : null
            };

            // Используем асинхронную очередь вместо синхронного сохранения
            if (_auditLogQueue != null)
            {
                _auditLogQueue.EnqueueAuditLog(auditLog);
                _logger.LogDebug(
                    "AuditLog добавлен в очередь. Action: {Action}, UserId: {UserId}, CorrelationId: {CorrelationId}", 
                    action, userId, correlationId);
            }
            else
            {
                // Fallback: синхронное сохранение, если очередь не доступна
                await _auditRepository.SaveAuditLogAsync(auditLog, cancellationToken);
                _logger.LogDebug(
                    "AuditLog сохранен синхронно. Action: {Action}, UserId: {UserId}, CorrelationId: {CorrelationId}", 
                    action, userId, correlationId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Ошибка логирования действия: {Action}, UserId: {UserId}, CorrelationId: {CorrelationId}", 
                action, userId, correlationId);
        }
    }

    public async Task LogEMKChangeAsync(
        string userId,
        Guid emkId,
        string action,
        Dictionary<string, object>? oldValues = null,
        Dictionary<string, object>? newValues = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var changes = new Dictionary<string, object>();
        if (oldValues != null) changes["OldValues"] = oldValues;
        if (newValues != null) changes["NewValues"] = newValues;

        await LogActionAsync(
            userId,
            $"EMK.{action}",
            "EMK",
            emkId.ToString(),
            $"Изменение ЭМК: {action}",
            ipAddress,
            null,
            changes,
            correlationId: null,
            cancellationToken);
    }

    public async Task LogScheduleChangeAsync(
        string userId,
        Guid scheduleId,
        string action,
        Dictionary<string, object>? changes = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        await LogActionAsync(
            userId,
            $"Schedule.{action}",
            "Schedule",
            scheduleId.ToString(),
            $"Изменение расписания: {action}",
            ipAddress,
            null,
            changes,
            correlationId: null,
            cancellationToken);
    }

    public async Task LogPersonalDataAccessAsync(
        string userId,
        Guid patientId,
        string accessType,
        string? reason = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var changes = new Dictionary<string, object>
        {
            ["AccessType"] = accessType,
            ["PatientId"] = patientId.ToString()
        };
        if (!string.IsNullOrEmpty(reason))
            changes["Reason"] = reason;

        await LogActionAsync(
            userId,
            "PersonalData.Access",
            "PersonalData",
            patientId.ToString(),
            $"Доступ к персональным данным пациента: {accessType}",
            ipAddress,
            null,
            changes,
            correlationId: null,
            cancellationToken);
    }

    public async Task LogExportAsync(
        string userId,
        string exportType,
        string? entityType = null,
        Dictionary<string, object>? parameters = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var changes = new Dictionary<string, object>
        {
            ["ExportType"] = exportType
        };
        if (!string.IsNullOrEmpty(entityType))
            changes["EntityType"] = entityType;
        if (parameters != null)
        {
            foreach (var param in parameters)
                changes[param.Key] = param.Value;
        }

        await LogActionAsync(
            userId,
            "Data.Export",
            entityType ?? "Data",
            null,
            $"Экспорт данных: {exportType}",
            ipAddress,
            null,
            changes,
            correlationId: null,
            cancellationToken);
    }

    public async Task<(List<AuditLog> logs, int totalCount)> GetAuditLogsAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        string? entityId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        return await _auditRepository.GetAuditLogsAsync(
            userId, action, entityType, entityId, startDate, endDate, page, pageSize, cancellationToken);
    }

    public async Task<byte[]> ExportAuditLogsToCsvAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var (logs, _) = await GetAuditLogsAsync(
            userId, action, entityType, null, startDate, endDate, 1, int.MaxValue, cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Id,UserId,UserName,Action,EntityType,EntityId,Timestamp,IpAddress,Changes");

        foreach (var log in logs)
        {
            csv.AppendLine($"{log.Id},{log.UserId},{EscapeCsv(log.UserName ?? "")},{EscapeCsv(log.Action)},{EscapeCsv(log.EntityType)},{EscapeCsv(log.EntityId ?? "")},{log.Timestamp:yyyy-MM-dd HH:mm:ss},{EscapeCsv(log.IpAddress ?? "")},{EscapeCsv(log.ChangesJson ?? "")}");
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    public async Task<byte[]> ExportAuditLogsToExcelAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var (logs, _) = await GetAuditLogsAsync(
            userId, action, entityType, null, startDate, endDate, 1, int.MaxValue, cancellationToken);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Журнал аудита");

        // Заголовки
        worksheet.Cell(1, 1).Value = "Id";
        worksheet.Cell(1, 2).Value = "UserId";
        worksheet.Cell(1, 3).Value = "UserName";
        worksheet.Cell(1, 4).Value = "Action";
        worksheet.Cell(1, 5).Value = "EntityType";
        worksheet.Cell(1, 6).Value = "EntityId";
        worksheet.Cell(1, 7).Value = "Timestamp";
        worksheet.Cell(1, 8).Value = "IpAddress";
        worksheet.Cell(1, 9).Value = "Changes";

        // Стиль заголовков
        var headerRange = worksheet.Range(1, 1, 1, 9);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        // Данные
        for (int i = 0; i < logs.Count; i++)
        {
            var log = logs[i];
            var row = i + 2;
            worksheet.Cell(row, 1).Value = log.Id.ToString();
            worksheet.Cell(row, 2).Value = log.UserId;
            worksheet.Cell(row, 3).Value = log.UserName ?? "";
            worksheet.Cell(row, 4).Value = log.Action;
            worksheet.Cell(row, 5).Value = log.EntityType;
            worksheet.Cell(row, 6).Value = log.EntityId ?? "";
            worksheet.Cell(row, 7).Value = log.Timestamp;
            worksheet.Cell(row, 8).Value = log.IpAddress ?? "";
            worksheet.Cell(row, 9).Value = log.ChangesJson ?? "";
        }

        // Автоподбор ширины колонок
        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<int> CleanupOldAuditLogsAsync(int? daysToKeep = null, CancellationToken cancellationToken = default)
    {
        // Используем значение из конфигурации, если не указано явно
        var retentionDays = daysToKeep ?? _defaultRetentionDays;
        return await _auditRepository.CleanupOldAuditLogsAsync(retentionDays, cancellationToken);
    }

    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}





