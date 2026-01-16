namespace RehabCenter.Application.DTOs.Dashboard;

/// <summary>
/// DTO для чтения из Materialized View DashboardStats
/// Используется для быстрого получения статистики Dashboard без сложных запросов
/// </summary>
public class DashboardStatsDto
{
    public int ActivePatients { get; set; }
    public int TodayAppointments { get; set; }
    public int AvailableBeds { get; set; }
    public int ActiveRehabCourses { get; set; }
    public int TotalPatients { get; set; }
    public int TotalStaff { get; set; }
    public DateTime LastUpdated { get; set; }
}

