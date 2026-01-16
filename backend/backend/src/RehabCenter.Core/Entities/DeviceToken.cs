namespace RehabCenter.Core.Entities;

/// <summary>
/// Токен устройства для push уведомлений
/// </summary>
public class DeviceToken : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public string Token { get; set; } = string.Empty; // FCM token, APN token, etc. (переименовано из DeviceToken)
    public string Platform { get; set; } = string.Empty; // "android", "ios", "web"
    public string? DeviceName { get; set; }
    public string? DeviceModel { get; set; }
    public string? AppVersion { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastUsedAt { get; set; }
}
