namespace RehabCenter.API.Helpers;

/// <summary>
/// Вспомогательный класс для работы с DateTime в контексте PostgreSQL
/// </summary>
public static class DateTimeHelper
{
    /// <summary>
    /// Преобразует DateTime в UTC, если он не в UTC
    /// </summary>
    public static DateTime ToUtc(DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Utc)
            return dateTime;
        
        if (dateTime.Kind == DateTimeKind.Unspecified)
            return DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
        
        return dateTime.ToUniversalTime();
    }

    /// <summary>
    /// Преобразует nullable DateTime в UTC
    /// </summary>
    public static DateTime? ToUtc(DateTime? dateTime)
    {
        if (!dateTime.HasValue)
            return null;
        
        return ToUtc(dateTime.Value);
    }

    /// <summary>
    /// Получает дату (Date) в UTC
    /// </summary>
    public static DateTime GetDateUtc(DateTime dateTime)
    {
        var utc = ToUtc(dateTime);
        return utc.Date;
    }
}






