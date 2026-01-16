using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для мониторинга и алертов
/// V3.0: Мониторинг Break-Glass Access, BusinessRuleException, QualityIncidents
/// </summary>
public class MonitoringService : IMonitoringService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<MonitoringService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IEmailService? _emailService;

    public MonitoringService(
        RehabCenterDbContext context,
        ILogger<MonitoringService> logger,
        IConfiguration configuration,
        IEmailService? emailService = null)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
        _emailService = emailService;
    }

    public async Task CheckBreakGlassAccessAlertsAsync(CancellationToken cancellationToken = default)
    {
        var alertsEnabled = _configuration.GetValue<bool>("Monitoring:BreakGlassAccessAlerts:Enabled", true);
        if (!alertsEnabled)
            return;

        var threshold = _configuration.GetValue<int>("Monitoring:BreakGlassAccessAlerts:Threshold", 5);
        var timeWindowMinutes = _configuration.GetValue<int>("Monitoring:BreakGlassAccessAlerts:TimeWindowMinutes", 60);

        var timeWindowStart = DateTime.UtcNow.AddMinutes(-timeWindowMinutes);

        var accessCount = await _context.BreakGlassAccesses
            .Where(a => a.CreatedAt >= timeWindowStart && !a.IsDeleted)
            .CountAsync(cancellationToken);

        if (accessCount >= threshold)
        {
            _logger.LogWarning(
                "⚠️ ALERT: Break-Glass Access threshold exceeded. Count: {Count} in last {Minutes} minutes (Threshold: {Threshold})",
                accessCount, timeWindowMinutes, threshold);

            await SendAlertEmailAsync(
                "Break-Glass Access Alert",
                $"Обнаружено {accessCount} запросов экстренного доступа за последние {timeWindowMinutes} минут. " +
                $"Порог: {threshold}.",
                cancellationToken);
        }
    }

    public async Task CheckQualityIncidentAlertsAsync(CancellationToken cancellationToken = default)
    {
        var alertsEnabled = _configuration.GetValue<bool>("Monitoring:QualityIncidentAlerts:Enabled", true);
        if (!alertsEnabled)
            return;

        var severity = _configuration.GetValue<string>("Monitoring:QualityIncidentAlerts:Severity", "Critical");

        var criticalIncidents = await _context.QualityIncidents
            .Where(qi => qi.Severity == severity && 
                        qi.Status != "Resolved" && 
                        !qi.IsDeleted &&
                        qi.CreatedAt >= DateTime.UtcNow.AddHours(-24))
            .CountAsync(cancellationToken);

        if (criticalIncidents > 0)
        {
            _logger.LogWarning(
                "⚠️ ALERT: {Count} critical QualityIncidents found in last 24 hours",
                criticalIncidents);

            await SendAlertEmailAsync(
                "Quality Incident Alert",
                $"Обнаружено {criticalIncidents} критических инцидентов качества за последние 24 часа.",
                cancellationToken);
        }
    }

    public async Task<MonitoringMetricsDto> GetMetricsAsync(CancellationToken cancellationToken = default)
    {
        var last24Hours = DateTime.UtcNow.AddHours(-24);

        var breakGlassCount = await _context.BreakGlassAccesses
            .Where(a => a.CreatedAt >= last24Hours && !a.IsDeleted)
            .CountAsync(cancellationToken);

        var qualityIncidentsCount = await _context.QualityIncidents
            .Where(qi => qi.CreatedAt >= last24Hours && !qi.IsDeleted)
            .CountAsync(cancellationToken);

        var criticalIncidentsCount = await _context.QualityIncidents
            .Where(qi => qi.Severity == "Critical" && 
                        qi.CreatedAt >= last24Hours && 
                        !qi.IsDeleted)
            .CountAsync(cancellationToken);

        return new MonitoringMetricsDto
        {
            BreakGlassAccessCount24h = breakGlassCount,
            QualityIncidentsCount24h = qualityIncidentsCount,
            CriticalIncidentsCount24h = criticalIncidentsCount,
            Timestamp = DateTime.UtcNow
        };
    }

    private async Task SendAlertEmailAsync(string subject, string message, CancellationToken cancellationToken)
    {
        try
        {
            if (_emailService == null)
            {
                _logger.LogWarning("EmailService не настроен, алерт не отправлен");
                return;
            }

            var adminEmail = _configuration["Email:SecurityNotifications:AdminEmail"] 
                ?? _configuration["Email:From"] 
                ?? "azharkov73@gmail.com";

            var body = $@"
<h2>⚠️ АЛЕРТ МОНИТОРИНГА</h2>
<p>{message}</p>
<p><strong>Время:</strong> {DateTime.UtcNow:dd.MM.yyyy HH:mm:ss} UTC</p>
<p><strong>Система:</strong> RehabCenter v3.0</p>
";

            await _emailService.SendEmailAsync(
                adminEmail,
                $"⚠️ {subject}",
                body,
                isHtml: true,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Alert email sent to {Email}", adminEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отправке алерта по email");
        }
    }
}

/// <summary>
/// Интерфейс для сервиса мониторинга
/// </summary>
public interface IMonitoringService
{
    Task CheckBreakGlassAccessAlertsAsync(CancellationToken cancellationToken = default);
    Task CheckQualityIncidentAlertsAsync(CancellationToken cancellationToken = default);
    Task<MonitoringMetricsDto> GetMetricsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO для метрик мониторинга
/// </summary>
public class MonitoringMetricsDto
{
    public int BreakGlassAccessCount24h { get; set; }
    public int QualityIncidentsCount24h { get; set; }
    public int CriticalIncidentsCount24h { get; set; }
    public DateTime Timestamp { get; set; }
}







