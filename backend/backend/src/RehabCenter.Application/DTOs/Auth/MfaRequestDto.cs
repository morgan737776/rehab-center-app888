using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Auth;

/// <summary>
/// DTO для включения MFA
/// </summary>
public class EnableMfaRequestDto
{
    /// <summary>
    /// TOTP код для верификации (6 цифр)
    /// </summary>
    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = string.Empty;
}

/// <summary>
/// DTO для верификации MFA при входе
/// </summary>
public class VerifyMfaRequestDto
{
    /// <summary>
    /// Email пользователя
    /// </summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Пароль пользователя
    /// </summary>
    [Required]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// TOTP код (6 цифр)
    /// </summary>
    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = string.Empty;
}

/// <summary>
/// DTO для ответа с QR-кодом
/// </summary>
public class MfaSetupResponseDto
{
    /// <summary>
    /// Секретный ключ для TOTP (в base32)
    /// </summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>
    /// QR-код в формате base64 (data URI)
    /// </summary>
    public string QrCodeUri { get; set; } = string.Empty;

    /// <summary>
    /// URL для ручного ввода в приложение аутентификации
    /// </summary>
    public string ManualEntryKey { get; set; } = string.Empty;
}


