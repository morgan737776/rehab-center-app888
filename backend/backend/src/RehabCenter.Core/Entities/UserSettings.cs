namespace RehabCenter.Core.Entities;

/// <summary>
/// Настройки пользователя
/// </summary>
public class UserSettings : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    // Уведомления
    public bool EmailNotifications { get; set; } = true;
    public bool PushNotifications { get; set; } = true;
    public bool SmsNotifications { get; set; } = false;
    public bool NotificationSound { get; set; } = true;
    public bool NotificationEmailDigest { get; set; } = false;
    public string NotificationEmailFrequency { get; set; } = "daily"; // daily, weekly, never

    // Региональные настройки
    public string Language { get; set; } = "ru";
    public string Theme { get; set; } = "light"; // light, dark, auto
    public string Timezone { get; set; } = "Europe/Moscow";
    public string DateFormat { get; set; } = "dd.MM.yyyy";
    public string TimeFormat { get; set; } = "24"; // 12 or 24

    // Внешний вид
    public bool CompactMode { get; set; } = false;
    public string Density { get; set; } = "comfortable"; // comfortable, compact
    public string FontSize { get; set; } = "medium"; // small, medium, large

    // Безопасность
    public bool TwoFactorAuth { get; set; } = false;
    public int SessionTimeout { get; set; } = 30; // minutes
    public bool LoginAlerts { get; set; } = true;
    public bool PasswordExpiry { get; set; } = false;
    public int PasswordExpiryDays { get; set; } = 90;
}






