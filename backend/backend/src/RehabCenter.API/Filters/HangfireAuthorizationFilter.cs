using Hangfire.Dashboard;

namespace RehabCenter.API.Filters;

/// <summary>
/// Фильтр авторизации для Hangfire Dashboard - только администраторы
/// </summary>
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        
        // Проверяем, что пользователь аутентифицирован
        if (!httpContext.User.Identity?.IsAuthenticated ?? true)
        {
            return false;
        }
        
        // Проверяем, что пользователь имеет роль администратора
        return httpContext.User.IsInRole("Admin") || httpContext.User.IsInRole("Administrator");
    }
}

