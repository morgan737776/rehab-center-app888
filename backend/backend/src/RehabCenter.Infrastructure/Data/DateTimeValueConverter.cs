using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// ValueConverter для автоматического преобразования DateTime в UTC при загрузке из БД
/// </summary>
public class DateTimeUtcValueConverter : ValueConverter<DateTime, DateTime>
{
    public DateTimeUtcValueConverter()
        : base(
            // Преобразование при сохранении в БД - уже должно быть UTC
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
            // Преобразование при загрузке из БД - всегда делаем UTC
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
    }
}

/// <summary>
/// ValueConverter для автоматического преобразования nullable DateTime в UTC при загрузке из БД
/// </summary>
public class NullableDateTimeUtcValueConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableDateTimeUtcValueConverter()
        : base(
            // Преобразование при сохранении в БД - уже должно быть UTC
            v => v.HasValue
                ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : v.Value.ToUniversalTime())
                : null,
            // Преобразование при загрузке из БД - всегда делаем UTC
            v => v.HasValue
                ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc))
                : null)
    {
    }
}






