using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для управления безопасностью и экстренным доступом (Break-Glass)
/// V3.0: Enterprise-level security
/// </summary>
public class SecurityService : ISecurityService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SecurityService> _logger;
    private readonly IEmailService? _emailService;

    public SecurityService(
        RehabCenterDbContext context,
        ILogger<SecurityService> logger,
        IEmailService? emailService = null)
    {
        _context = context;
        _logger = logger;
        _emailService = emailService;
    }

    public async Task<string> RequestEmergencyAccessAsync(
        Guid staffId,
        Guid resourceId,
        string resourceType,
        string reason,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Причина доступа обязательна", nameof(reason));
        }

        // Получаем информацию о сотруднике
        var staff = await _context.Staff
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == staffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
        {
            throw new InvalidOperationException($"Сотрудник с ID {staffId} не найден");
        }

        // Генерируем уникальный токен доступа
        var accessToken = GenerateAccessToken(staffId, resourceId, resourceType);

        // Создаем запись о Break-Glass доступе
        var breakGlassAccess = new BreakGlassAccess
        {
            UserId = staff.UserId ?? Guid.Empty,
            ResourceId = resourceId,
            ResourceType = resourceType,
            Reason = reason,
            AccessToken = accessToken,
            StartTime = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(1), // Доступ на 1 час
            IsActive = true,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            MetadataJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                StaffId = staffId,
                StaffName = $"{staff.LastName} {staff.FirstName} {staff.MiddleName}".Trim(),
                RequestedAt = DateTime.UtcNow
            })
        };

        _context.BreakGlassAccesses.Add(breakGlassAccess);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogWarning(
            "Break-Glass Access granted: Staff {StaffId} ({StaffName}) accessed {ResourceType} {ResourceId}. Reason: {Reason}",
            staffId, $"{staff.LastName} {staff.FirstName}", resourceType, resourceId, reason);

        // Отправляем уведомление администратору безопасности
        await NotifySecurityAdministratorAsync(staff, resourceId, resourceType, reason, cancellationToken);

        return accessToken;
    }

    public async Task<bool> ValidateEmergencyAccessTokenAsync(
        string token,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default)
    {
        var access = await _context.BreakGlassAccesses
            .FirstOrDefaultAsync(
                a => a.AccessToken == token &&
                     a.ResourceId == resourceId &&
                     a.ResourceType == resourceType &&
                     a.IsActive &&
                     !a.IsDeleted,
                cancellationToken);

        if (access == null)
        {
            return false;
        }

        // Проверяем срок действия
        if (DateTime.UtcNow > access.ExpiresAt)
        {
            _logger.LogWarning(
                "Break-Glass Access token expired: {Token} for {ResourceType} {ResourceId}",
                token, resourceType, resourceId);
            return false;
        }

        return true;
    }

    public async Task<bool> RevokeEmergencyAccessAsync(
        string token,
        Guid revokedByStaffId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var access = await _context.BreakGlassAccesses
            .FirstOrDefaultAsync(
                a => a.AccessToken == token && a.IsActive && !a.IsDeleted,
                cancellationToken);

        if (access == null)
        {
            return false;
        }

        access.IsActive = false;
        access.RevokedAt = DateTime.UtcNow;
        access.RevokedByUserId = revokedByStaffId;
        access.RevocationReason = reason ?? "Отозван администратором";

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Break-Glass Access revoked: Token {Token} by Staff {StaffId}",
            token, revokedByStaffId);

        return true;
    }

    /// <summary>
    /// Генерация уникального токена доступа
    /// </summary>
    private string GenerateAccessToken(Guid staffId, Guid resourceId, string resourceType)
    {
        var data = $"{staffId}:{resourceId}:{resourceType}:{DateTime.UtcNow:O}";
        var bytes = Encoding.UTF8.GetBytes(data);
        var hash = SHA256.HashData(bytes);
        return Convert.ToBase64String(hash).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }

    /// <summary>
    /// Уведомление администратора безопасности о Break-Glass доступе
    /// </summary>
    private async Task NotifySecurityAdministratorAsync(
        Staff staff,
        Guid resourceId,
        string resourceType,
        string reason,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_emailService == null)
            {
                _logger.LogWarning("EmailService не настроен, уведомление не отправлено");
                return;
            }

            // Получаем email администратора безопасности из конфигурации
            // В реальной системе это должно быть из настроек или ролей
            var adminEmail = "security@rehabcenter.local"; // TODO: Из конфигурации

            var subject = $"⚠️ BREAK-GLASS ACCESS: {resourceType} {resourceId}";
            var body = $@"
<h2>Экстренный доступ к защищенному ресурсу</h2>

<p><strong>Сотрудник:</strong> {staff.LastName} {staff.FirstName} {staff.MiddleName}</p>
<p><strong>Должность:</strong> {staff.Position}</p>
<p><strong>Ресурс:</strong> {resourceType} (ID: {resourceId})</p>
<p><strong>Причина:</strong> {reason}</p>
<p><strong>Время доступа:</strong> {DateTime.UtcNow:dd.MM.yyyy HH:mm:ss} UTC</p>

<p><strong>⚠️ Требуется проверка!</strong></p>

<p>Это автоматическое уведомление о Break-Glass доступе. Пожалуйста, проверьте обоснованность доступа.</p>
";

            await _emailService.SendEmailAsync(
                adminEmail,
                subject,
                body,
                isHtml: true,
                cancellationToken);

            _logger.LogInformation(
                "Security notification sent to {AdminEmail} for Break-Glass Access by Staff {StaffId}",
                adminEmail, staff.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Ошибка при отправке уведомления администратору безопасности о Break-Glass доступе");
        }
    }
}

