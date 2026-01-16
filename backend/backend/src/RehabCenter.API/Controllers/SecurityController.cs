using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления безопасностью и экстренным доступом (Break-Glass)
/// V3.0: Enterprise-level security
/// </summary>
[ApiController]
[Route("api/security")]
[Authorize]
public class SecurityController : ControllerBase
{
    private readonly ISecurityService _securityService;
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SecurityController> _logger;

    public SecurityController(
        ISecurityService securityService,
        RehabCenterDbContext context,
        ILogger<SecurityController> logger)
    {
        _securityService = securityService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Запросить экстренный доступ к ресурсу (Break-Glass Access)
    /// </summary>
    [HttpPost("break-glass")]
    [ProducesResponseType(typeof(BreakGlassAccessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RequestEmergencyAccess(
        [FromBody] RequestBreakGlassAccessDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var staffId = await GetCurrentStaffIdAsync(cancellationToken);
            if (staffId == null)
            {
                return Unauthorized(new { error = "Staff ID not found for current user" });
            }

            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers["User-Agent"].ToString();

            var token = await _securityService.RequestEmergencyAccessAsync(
                staffId.Value,
                dto.ResourceId,
                dto.ResourceType,
                dto.Reason,
                ipAddress,
                userAgent,
                cancellationToken);

            _logger.LogInformation(
                "Break-Glass Access requested: Staff {StaffId}, Resource {ResourceType} {ResourceId}",
                staffId, dto.ResourceType, dto.ResourceId);

            return Ok(new BreakGlassAccessResponse
            {
                AccessToken = token,
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                Message = "Break-Glass Access granted"
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid Break-Glass Access request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error requesting Break-Glass Access");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Проверить валидность токена экстренного доступа
    /// </summary>
    [HttpPost("break-glass/validate")]
    [ProducesResponseType(typeof(ValidateTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateEmergencyAccessToken(
        [FromBody] ValidateBreakGlassTokenDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var isValid = await _securityService.ValidateEmergencyAccessTokenAsync(
                dto.Token,
                dto.ResourceId,
                dto.ResourceType,
                cancellationToken);

            return Ok(new ValidateTokenResponse
            {
                Valid = isValid,
                Message = isValid ? "Token is valid" : "Token is invalid or expired"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating Break-Glass Access token");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Отозвать экстренный доступ
    /// </summary>
    [HttpPost("break-glass/revoke")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RevokeEmergencyAccess(
        [FromBody] RevokeBreakGlassAccessDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var staffId = await GetCurrentStaffIdAsync(cancellationToken);
            if (staffId == null)
            {
                return Unauthorized(new { error = "Staff ID not found for current user" });
            }

            var revoked = await _securityService.RevokeEmergencyAccessAsync(
                dto.Token,
                staffId.Value,
                dto.Reason,
                cancellationToken);

            if (!revoked)
            {
                return BadRequest(new { error = "Token not found or already revoked" });
            }

            _logger.LogInformation(
                "Break-Glass Access revoked: Token {Token} by Staff {StaffId}",
                dto.Token, staffId);

            return Ok(new { message = "Break-Glass Access revoked successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking Break-Glass Access");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить историю экстренного доступа (только для администраторов)
    /// </summary>
    [HttpGet("break-glass/history")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(IEnumerable<BreakGlassAccessHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBreakGlassHistory(
        [FromQuery] Guid? resourceId = null,
        [FromQuery] string? resourceType = null,
        [FromQuery] bool? activeOnly = null,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        // TODO: Реализовать получение истории через сервис
        // Пока возвращаем заглушку
        return Ok(new List<BreakGlassAccessHistoryDto>());
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? User.FindFirst("sub")?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User ID not found in claims");
        }
        
        return userId;
    }

    private async Task<Guid?> GetCurrentStaffIdAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var staff = await _context.Staff
            .Where(s => s.UserId == userId && !s.IsDeleted && s.IsActive)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        
        return staff != Guid.Empty ? staff : null;
    }
}

#region DTOs

public class RequestBreakGlassAccessDto
{
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public class BreakGlassAccessResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ValidateBreakGlassTokenDto
{
    public string Token { get; set; } = string.Empty;
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
}

public class ValidateTokenResponse
{
    public bool Valid { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class RevokeBreakGlassAccessDto
{
    public string Token { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public class BreakGlassAccessHistoryDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsActive { get; set; }
    public DateTime? RevokedAt { get; set; }
}

#endregion

