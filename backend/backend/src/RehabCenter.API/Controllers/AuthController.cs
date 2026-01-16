using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using QRCoder;
using RehabCenter.Application.DTOs.Auth;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RehabCenterDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IUserActivityService _activityService;
    private readonly IConfiguration _configuration;
    private readonly IBreakGlassService? _breakGlassService;
    private readonly ILogger<AuthController>? _logger;

    public AuthController(
        IAuthService authService,
        UserManager<ApplicationUser> userManager,
        RehabCenterDbContext context,
        IWebHostEnvironment environment,
        IUserActivityService activityService,
        IConfiguration configuration,
        IBreakGlassService? breakGlassService = null,
        ILogger<AuthController>? logger = null)
    {
        _authService = authService;
        _userManager = userManager;
        _context = context;
        _environment = environment;
        _activityService = activityService;
        _configuration = configuration;
        _breakGlassService = breakGlassService;
        _logger = logger;
    }

    private string? GetClientIpAddress()
    {
        return Request.Headers.ContainsKey("X-Forwarded-For")
            ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
            : HttpContext.Connection.RemoteIpAddress?.ToString();
    }

    private string? GetUserAgent()
    {
        return Request.Headers.ContainsKey("User-Agent")
            ? Request.Headers["User-Agent"].ToString()
            : null;
    }

    /// <summary>
    /// Вход в систему
    /// </summary>
    /// <param name="request">Данные для входа (email и пароль)</param>
    /// <returns>JWT токен и данные пользователя</returns>
    /// <response code="200">Успешный вход, возвращает access token и refresh token</response>
    /// <response code="401">Неверный email или пароль</response>
    /// <response code="400">Неверные данные запроса</response>
    /// <remarks>
    /// Пример запроса:
    /// 
    ///     POST /api/auth/login
    ///     {
    ///         "email": "user@example.com",
    ///         "password": "Password123!"
    ///     }
    /// </remarks>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        // Валидация модели
        if (request == null)
        {
            return BadRequest(new { message = "Request body is required" });
        }

        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors.Select(e => e.ErrorMessage))
                .ToList();
            return BadRequest(new { message = "Validation failed", errors = errors });
        }

        try
        {
            var response = await _authService.LoginAsync(request);
            
            // Обновляем LastLoginAt
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user != null)
            {
                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                // Логирование активности
                try
                {
                    await _activityService.LogActivityAsync(
                        user.Id,
                        "user.login",
                        "Успешный вход в систему",
                        GetClientIpAddress(),
                        GetUserAgent());
                }
                catch { }
            }

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            // Логирование неудачной попытки входа
            try
            {
                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user != null)
                {
                    await _activityService.LogActivityAsync(
                        user.Id,
                        "user.login_failed",
                        $"Неудачная попытка входа: {ex.Message}",
                        GetClientIpAddress(),
                        GetUserAgent());
                }
            }
            catch { }

            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при входе пользователя {Email}", request.Email);
            return StatusCode(500, new { message = "Ошибка при входе в систему", error = ex.Message });
        }
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        try
        {
            var response = await _authService.RefreshTokenAsync(request);
            
            // Логирование успешного refresh (без чувствительных данных)
            try
            {
                var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "unknown";
                // Логируем только факт успешного refresh, без токенов
                await _activityService.LogActivityAsync(
                    response.User.Id,
                    "auth.token_refreshed",
                    "Токен успешно обновлен",
                    GetClientIpAddress(),
                    GetUserAgent());
            }
            catch { /* Игнорируем ошибки логирования активности */ }

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            // Детальное логирование неудачного refresh
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "unknown";
            // Логируем попытку refresh с невалидным токеном (возможная атака или истекший токен)
            // Не логируем сам токен из соображений безопасности
            
            return Unauthorized(new { 
                message = ex.Message,
                correlationId = correlationId
            });
        }
        catch (Exception ex)
        {
            // Логируем неожиданные ошибки при refresh
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "unknown";
            return StatusCode(500, new { 
                message = "Ошибка при обновлении токена",
                correlationId = correlationId
            });
        }
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto request)
    {
        await _authService.LogoutAsync(request.RefreshToken);

        // Логирование активности
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId != null && Guid.TryParse(userId, out var userIdGuid))
            {
                await _activityService.LogActivityAsync(
                    userIdGuid,
                    "user.logout",
                    "Выход из системы",
                    GetClientIpAddress(),
                    GetUserAgent());
            }
        }
        catch { }

        return Ok(new { message = "Logged out successfully" });
    }

    [HttpGet("profile")]
    [Authorize]
    public async Task<IActionResult> GetProfile()
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            var user = await _context.Users
                .Include(u => u.Staff)
                .FirstOrDefaultAsync(u => u.Id == Guid.Parse(userId));
            
            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            var staffPhone = user.Staff?.Phone;

            return Ok(new
            {
                id = user.Id,
                firstName = user.FirstName,
                lastName = user.LastName,
                middleName = user.MiddleName,
                email = user.Email,
                phone = staffPhone ?? string.Empty,
                roles = roles,
                staffId = user.Staff?.Id, // V4.0: Добавлен staffId для виджетов "Мой кабинет"
                isActive = user.IsActive,
                createdAt = user.CreatedAt,
                lastLoginAt = user.LastLoginAt
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении профиля", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Staff)
            .FirstOrDefaultAsync(u => u.Id == Guid.Parse(userId));
        
        if (user == null)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.FirstName))
            user.FirstName = dto.FirstName;
        if (!string.IsNullOrEmpty(dto.LastName))
            user.LastName = dto.LastName;
        if (dto.MiddleName != null)
            user.MiddleName = dto.MiddleName;

        if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null && existingUser.Id != user.Id)
                return BadRequest(new { message = "Email уже используется" });

            user.Email = dto.Email;
            user.UserName = dto.Email;
        }

        // Обновить телефон через связанный Staff, если есть
        if (user.Staff != null && !string.IsNullOrEmpty(dto.Phone))
        {
            user.Staff.Phone = dto.Phone;
            _context.Staff.Update(user.Staff);
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка обновления профиля", errors = result.Errors.Select(e => e.Description) });

        await _context.SaveChangesAsync();
        return Ok(new { message = "Профиль обновлен" });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] UserChangePasswordDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound();

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Ошибка смены пароля", errors = result.Errors.Select(e => e.Description) });
        }

        // Логирование активности
        try
        {
            await _activityService.LogActivityAsync(
                user.Id,
                "user.password_changed",
                "Пользователь изменил свой пароль",
                GetClientIpAddress(),
                GetUserAgent());
        }
        catch { }

        return Ok(new { message = "Пароль успешно изменен" });
    }

    [HttpGet("settings")]
    [Authorize]
    public async Task<IActionResult> GetSettings()
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            var userSettings = await _context.UserSettings
                .FirstOrDefaultAsync(us => us.UserId == Guid.Parse(userId) && !us.IsDeleted);

            if (userSettings == null)
            {
                // Создаем настройки по умолчанию
                var defaultSettings = new Core.Entities.UserSettings
                {
                    UserId = Guid.Parse(userId),
                };
                _context.UserSettings.Add(defaultSettings);
                await _context.SaveChangesAsync();
                userSettings = defaultSettings;
            }

            return Ok(new
            {
                emailNotifications = userSettings.EmailNotifications,
                pushNotifications = userSettings.PushNotifications,
                smsNotifications = userSettings.SmsNotifications,
                notificationSound = userSettings.NotificationSound,
                notificationEmailDigest = userSettings.NotificationEmailDigest,
                notificationEmailFrequency = userSettings.NotificationEmailFrequency,
                language = userSettings.Language,
                theme = userSettings.Theme,
                timezone = userSettings.Timezone,
                dateFormat = userSettings.DateFormat,
                timeFormat = userSettings.TimeFormat,
                compactMode = userSettings.CompactMode,
                density = userSettings.Density,
                fontSize = userSettings.FontSize,
                twoFactorAuth = userSettings.TwoFactorAuth,
                sessionTimeout = userSettings.SessionTimeout,
                loginAlerts = userSettings.LoginAlerts,
                passwordExpiry = userSettings.PasswordExpiry,
                passwordExpiryDays = userSettings.PasswordExpiryDays,
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении настроек пользователя");
            return StatusCode(500, new { message = "Ошибка при получении настроек", error = ex.Message });
        }
    }

    [HttpPut("settings")]
    [Authorize]
    public async Task<IActionResult> UpdateSettings([FromBody] Dictionary<string, object> settings)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var userSettings = await _context.UserSettings
            .FirstOrDefaultAsync(us => us.UserId == Guid.Parse(userId) && !us.IsDeleted);

        if (userSettings == null)
        {
            userSettings = new Core.Entities.UserSettings
            {
                UserId = Guid.Parse(userId),
            };
            _context.UserSettings.Add(userSettings);
        }

        // Обновляем настройки из словаря
        if (settings.TryGetValue("emailNotifications", out var emailNotif) && emailNotif is bool)
            userSettings.EmailNotifications = (bool)emailNotif;
        if (settings.TryGetValue("pushNotifications", out var pushNotif) && pushNotif is bool)
            userSettings.PushNotifications = (bool)pushNotif;
        if (settings.TryGetValue("smsNotifications", out var smsNotif) && smsNotif is bool)
            userSettings.SmsNotifications = (bool)smsNotif;
        if (settings.TryGetValue("notificationSound", out var sound) && sound is bool)
            userSettings.NotificationSound = (bool)sound;
        if (settings.TryGetValue("notificationEmailDigest", out var digest) && digest is bool)
            userSettings.NotificationEmailDigest = (bool)digest;
        if (settings.TryGetValue("notificationEmailFrequency", out var freq) && freq is string)
            userSettings.NotificationEmailFrequency = (string)freq;
        if (settings.TryGetValue("language", out var lang) && lang is string)
            userSettings.Language = (string)lang;
        if (settings.TryGetValue("theme", out var theme) && theme is string)
            userSettings.Theme = (string)theme;
        if (settings.TryGetValue("timezone", out var tz) && tz is string)
            userSettings.Timezone = (string)tz;
        if (settings.TryGetValue("dateFormat", out var df) && df is string)
            userSettings.DateFormat = (string)df;
        if (settings.TryGetValue("timeFormat", out var tf) && tf is string)
            userSettings.TimeFormat = (string)tf;
        if (settings.TryGetValue("compactMode", out var compact) && compact is bool)
            userSettings.CompactMode = (bool)compact;
        if (settings.TryGetValue("density", out var density) && density is string)
            userSettings.Density = (string)density;
        if (settings.TryGetValue("fontSize", out var fontSize) && fontSize is string)
            userSettings.FontSize = (string)fontSize;
        if (settings.TryGetValue("twoFactorAuth", out var twoFactor) && twoFactor is bool)
            userSettings.TwoFactorAuth = (bool)twoFactor;
        if (settings.TryGetValue("sessionTimeout", out var timeout))
        {
            if (timeout is int intTimeout)
                userSettings.SessionTimeout = intTimeout;
            else if (timeout is long longTimeout)
                userSettings.SessionTimeout = (int)longTimeout;
        }
        if (settings.TryGetValue("loginAlerts", out var alerts) && alerts is bool)
            userSettings.LoginAlerts = (bool)alerts;
        if (settings.TryGetValue("passwordExpiry", out var expiry) && expiry is bool)
            userSettings.PasswordExpiry = (bool)expiry;
        if (settings.TryGetValue("passwordExpiryDays", out var expiryDays))
        {
            if (expiryDays is int intDays)
                userSettings.PasswordExpiryDays = intDays;
            else if (expiryDays is long longDays)
                userSettings.PasswordExpiryDays = (int)longDays;
        }

        userSettings.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Настройки сохранены" });
    }

    [HttpGet("stats")]
    [Authorize]
    public async Task<IActionResult> GetUserStats()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var userGuid = Guid.Parse(userId);
        var staff = await _context.Staff
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userGuid);

        if (staff == null)
        {
            // Если пользователь не связан со Staff, возвращаем базовую статистику
            return Ok(new
            {
                totalAppointments = 0,
                completedAppointments = 0,
                activePatients = 0,
                totalHours = 0,
                lastActivity = DateTime.UtcNow,
            });
        }

        var appointments = await _context.Appointments
            .Where(a => !a.IsDeleted && a.StaffId == staff.Id)
            .ToListAsync();

        var totalAppointments = appointments.Count;
        var completedAppointments = appointments.Count(a => a.Status == Core.Enums.AppointmentStatus.Completed);

        var activePatients = await _context.RehabilitationCourses
            .Where(c => !c.IsDeleted && 
                       c.Status == Core.Enums.CourseStatus.Active &&
                       c.Appointments.Any(a => a.StaffId == staff.Id && !a.IsDeleted))
            .Select(c => c.PatientId)
            .Distinct()
            .CountAsync();

        var totalHours = appointments
            .Where(a => a.ActualStartTime.HasValue && a.ActualEndTime.HasValue)
            .Sum(a => (a.ActualEndTime!.Value - a.ActualStartTime!.Value).TotalHours);

        var lastActivity = appointments
            .Where(a => a.ActualEndTime.HasValue)
            .OrderByDescending(a => a.ActualEndTime)
            .Select(a => a.ActualEndTime!.Value)
            .FirstOrDefault();

        return Ok(new
        {
            totalAppointments,
            completedAppointments,
            activePatients,
            totalHours = Math.Round(totalHours, 1),
            lastActivity = lastActivity == default ? DateTime.UtcNow : lastActivity,
        });
    }

    [HttpPost("avatar")]
    [Authorize]
    public async Task<IActionResult> UploadAvatar([FromForm] IFormFile avatar)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        if (avatar == null || avatar.Length == 0)
            return BadRequest(new { message = "Файл не предоставлен" });

        // Валидация размера (максимум 2MB)
        if (avatar.Length > 2 * 1024 * 1024)
            return BadRequest(new { message = "Размер файла превышает 2 МБ" });

        // Валидация типа файла
        if (!avatar.ContentType.StartsWith("image/"))
            return BadRequest(new { message = "Файл должен быть изображением" });

        try
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, "uploads", "avatars");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileExtension = Path.GetExtension(avatar.FileName);
            var fileName = $"{userId}_{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Оптимизация: используем буферизацию для больших файлов
            const int bufferSize = 81920; // 80KB буфер для оптимизации I/O
            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true))
            {
                await avatar.CopyToAsync(stream, CancellationToken.None);
            }

            var avatarUrl = $"/uploads/avatars/{fileName}";

            // В будущем можно сохранить URL в UserSettings или ApplicationUser
            // Пока просто возвращаем URL

            return Ok(new { avatarUrl, message = "Аватар успешно загружен" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при загрузке аватара", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить QR-код для настройки MFA
    /// </summary>
    /// <returns>QR-код и секретный ключ для TOTP</returns>
    [HttpGet("mfa/setup")]
    [Authorize]
    [ProducesResponseType(typeof(MfaSetupResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetupMfa()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound(new { message = "User not found" });

        // Если MFA уже включен, возвращаем информацию о нем
        if (await _userManager.GetTwoFactorEnabledAsync(user))
        {
            var authenticatorKey = await _userManager.GetAuthenticatorKeyAsync(user);
            if (string.IsNullOrEmpty(authenticatorKey))
            {
                // Генерируем новый ключ
                await _userManager.ResetAuthenticatorKeyAsync(user);
                authenticatorKey = await _userManager.GetAuthenticatorKeyAsync(user);
            }

            var issuer = _configuration["MFA:Issuer"] ?? "RehabCenter";
            var accountName = $"{user.Email}";
            // Identity уже хранит ключ в base32 формате
            var manualEntryKey = authenticatorKey;

            var otpAuthUri = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountName)}?secret={manualEntryKey}&issuer={Uri.EscapeDataString(issuer)}";

            using var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(otpAuthUri, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrCodeBytes = qrCode.GetGraphic(20);
            var qrCodeBase64 = Convert.ToBase64String(qrCodeBytes);
            var qrCodeUri = $"data:image/png;base64,{qrCodeBase64}";

            return Ok(new MfaSetupResponseDto
            {
                Secret = manualEntryKey,
                QrCodeUri = qrCodeUri,
                ManualEntryKey = manualEntryKey
            });
        }

        // Генерируем новый секретный ключ для TOTP
        await _userManager.ResetAuthenticatorKeyAsync(user);
        var key = await _userManager.GetAuthenticatorKeyAsync(user);
        
        if (string.IsNullOrEmpty(key))
            return StatusCode(500, new { message = "Failed to generate authenticator key" });

        var issuerName = _configuration["MFA:Issuer"] ?? "RehabCenter";
        var email = user.Email ?? "user";
        // Identity уже хранит ключ в base32 формате
        var manualKey = key;

        var otpUri = $"otpauth://totp/{Uri.EscapeDataString(issuerName)}:{Uri.EscapeDataString(email)}?secret={manualKey}&issuer={Uri.EscapeDataString(issuerName)}";

        // Генерируем QR-код
        using var qrGen = new QRCodeGenerator();
        var qrData = qrGen.CreateQrCode(otpUri, QRCodeGenerator.ECCLevel.Q);
        using var qr = new PngByteQRCode(qrData);
        var qrBytes = qr.GetGraphic(20);
        var qrBase64 = Convert.ToBase64String(qrBytes);
        var qrUri = $"data:image/png;base64,{qrBase64}";

        return Ok(new MfaSetupResponseDto
        {
            Secret = manualKey,
            QrCodeUri = qrUri,
            ManualEntryKey = manualKey
        });
    }

    /// <summary>
    /// Включить MFA после верификации кода
    /// </summary>
    /// <param name="request">TOTP код для верификации</param>
    /// <returns>Успешный результат</returns>
    [HttpPost("mfa/enable")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EnableMfa([FromBody] EnableMfaRequestDto request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound(new { message = "User not found" });

        // Верифицируем код
        var is2faTokenValid = await _userManager.VerifyTwoFactorTokenAsync(
            user,
            _userManager.Options.Tokens.AuthenticatorTokenProvider,
            request.Code);

        if (!is2faTokenValid)
            return BadRequest(new { message = "Invalid verification code" });

        // Включаем MFA
        await _userManager.SetTwoFactorEnabledAsync(user, true);

        // Обновляем UserSettings
        var userSettings = await _context.UserSettings
            .FirstOrDefaultAsync(us => us.UserId == user.Id);

        if (userSettings != null)
        {
            userSettings.TwoFactorAuth = true;
            userSettings.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // Логирование активности
        try
        {
            await _activityService.LogActivityAsync(
                user.Id,
                "user.mfa_enabled",
                "MFA включен",
                GetClientIpAddress(),
                GetUserAgent());
        }
        catch { }

        return Ok(new { message = "MFA enabled successfully" });
    }

    /// <summary>
    /// Отключить MFA
    /// </summary>
    /// <returns>Успешный результат</returns>
    [HttpPost("mfa/disable")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> DisableMfa()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound(new { message = "User not found" });

        // Отключаем MFA
        await _userManager.SetTwoFactorEnabledAsync(user, false);

        // Обновляем UserSettings
        var userSettings = await _context.UserSettings
            .FirstOrDefaultAsync(us => us.UserId == user.Id);

        if (userSettings != null)
        {
            userSettings.TwoFactorAuth = false;
            userSettings.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // Логирование активности
        try
        {
            await _activityService.LogActivityAsync(
                user.Id,
                "user.mfa_disabled",
                "MFA отключен",
                GetClientIpAddress(),
                GetUserAgent());
        }
        catch { }

        return Ok(new { message = "MFA disabled successfully" });
    }

    /// <summary>
    /// Верифицировать MFA код при входе
    /// </summary>
    /// <param name="request">Email, пароль и TOTP код</param>
    /// <returns>JWT токен</returns>
    [HttpPost("mfa/verify")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyMfa([FromBody] VerifyMfaRequestDto request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
            return Unauthorized(new { message = "Invalid credentials" });

        // Проверяем пароль
        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
            return Unauthorized(new { message = "Invalid credentials" });

        // Проверяем, что MFA включен
        if (!await _userManager.GetTwoFactorEnabledAsync(user))
            return BadRequest(new { message = "MFA is not enabled for this user" });

        // Верифицируем TOTP код
        var isValid = await _userManager.VerifyTwoFactorTokenAsync(
            user,
            _userManager.Options.Tokens.AuthenticatorTokenProvider,
            request.Code);

        if (!isValid)
        {
            // Логирование неудачной попытки
            try
            {
                await _activityService.LogActivityAsync(
                    user.Id,
                    "user.mfa_verification_failed",
                    "Неудачная верификация MFA",
                    GetClientIpAddress(),
                    GetUserAgent());
            }
            catch { }

            return Unauthorized(new { message = "Invalid verification code" });
        }

        // Выполняем вход
        var response = await _authService.LoginAsync(new LoginRequestDto
        {
            Email = request.Email,
            Password = request.Password
        });

        // Обновляем LastLoginAt
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        // Логирование активности
        try
        {
            await _activityService.LogActivityAsync(
                user.Id,
                "user.login_mfa",
                "Успешный вход с MFA",
                GetClientIpAddress(),
                GetUserAgent());
        }
        catch { }

        return Ok(response);
    }

    /// <summary>
    /// Запросить экстренный доступ (Break-glass Access)
    /// Используется в критических ситуациях, когда врачу нужен доступ к данным пациента,
    /// к которым у него нет обычных прав доступа
    /// </summary>
    /// <param name="request">Запрос на экстренный доступ</param>
    /// <returns>Токен экстренного доступа и время истечения</returns>
    /// <response code="200">Экстренный доступ предоставлен</response>
    /// <response code="400">Неверные данные запроса</response>
    /// <response code="401">Не авторизован</response>
    /// <response code="403">Недостаточно прав для запроса экстренного доступа</response>
    /// <remarks>
    /// Пример запроса:
    /// 
    ///     POST /api/auth/break-glass-access
    ///     {
    ///         "resourceId": "guid-patient-id",
    ///         "resourceType": "Patient",
    ///         "reason": "Пациент поступил в коме, лечащего врача нет. Необходимо срочно просмотреть историю болезни",
    ///         "durationMinutes": 30
    ///     }
    /// </remarks>
    [HttpPost("break-glass-access")]
    [Authorize] // Требуется авторизация
    [ProducesResponseType(typeof(RehabCenter.Application.Services.Interfaces.BreakGlassAccessResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RequestBreakGlassAccess([FromBody] BreakGlassAccessRequestDto request)
    {
        try
        {
            // Получаем ID текущего пользователя
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Пользователь не авторизован" });
            }

            // Валидация: причина обязательна
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return BadRequest(new { message = "Причина доступа обязательна для экстренного доступа" });
            }

            // Валидация: минимум 10 символов в причине (чтобы избежать формальных причин типа "нужно")
            if (request.Reason.Trim().Length < 10)
            {
                return BadRequest(new { message = "Причина доступа должна содержать минимум 10 символов" });
            }

            if (_breakGlassService == null)
            {
                _logger?.LogError("BreakGlassService не зарегистрирован в DI контейнере");
                return StatusCode(500, new { message = "Сервис экстренного доступа недоступен" });
            }

            // Запрашиваем экстренный доступ
            var result = await _breakGlassService.RequestAccessAsync(
                userId: userId,
                resourceId: request.ResourceId,
                resourceType: request.ResourceType,
                reason: request.Reason.Trim(),
                durationMinutes: request.DurationMinutes ?? 30,
                ipAddress: GetClientIpAddress(),
                userAgent: GetUserAgent(),
                cancellationToken: default);

            _logger?.LogWarning(
                "⚠️ ЭКСТРЕННЫЙ ДОСТУП предоставлен: User={UserId}, Resource={ResourceType}/{ResourceId}, " +
                "Reason=\"{Reason}\", Expires={ExpiresAt}",
                userId, request.ResourceType, request.ResourceId, request.Reason, result.ExpiresAt);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger?.LogWarning(ex, "Неверный запрос на экстренный доступ: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger?.LogError(ex, "Ошибка при запросе экстренного доступа: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Неожиданная ошибка при запросе экстренного доступа");
            return StatusCode(500, new { message = "Внутренняя ошибка сервера при обработке запроса экстренного доступа" });
        }
    }

    /// <summary>
    /// Проверить, активен ли экстренный доступ для текущего пользователя и ресурса
    /// </summary>
    [HttpGet("break-glass-access/check")]
    [Authorize]
    [ProducesResponseType(typeof(BreakGlassAccessCheckResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckBreakGlassAccess([FromQuery] Guid resourceId, [FromQuery] string resourceType)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Пользователь не авторизован" });
            }

            if (_breakGlassService == null)
            {
                return Ok(new BreakGlassAccessCheckResult { IsActive = false });
            }

            var isActive = await _breakGlassService.IsAccessActiveAsync(userId, resourceId, resourceType);

            return Ok(new BreakGlassAccessCheckResult
            {
                IsActive = isActive,
                ResourceId = resourceId,
                ResourceType = resourceType
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при проверке экстренного доступа");
            return StatusCode(500, new { message = "Ошибка при проверке экстренного доступа" });
        }
    }
}

public class UpdateProfileDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public class UserChangePasswordDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}



