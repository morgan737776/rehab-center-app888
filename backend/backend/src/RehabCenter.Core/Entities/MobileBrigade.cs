namespace RehabCenter.Core.Entities;

/// <summary>
/// Мобильная бригада для выездной реабилитации
/// </summary>
public class MobileBrigade : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid LeaderId { get; set; }
    public Staff Leader { get; set; } = null!;
    public string? VehicleNumber { get; set; }
    public string? VehicleType { get; set; } // Тип транспорта
    public string? TeamMembersJson { get; set; } // JSON массив Guid участников бригады
    public bool IsActive { get; set; } = true;
    
    // Комплектование бригады
    public ICollection<MobileBrigadeMember> TeamMembers { get; set; } = new List<MobileBrigadeMember>();
    
    // Настройки синхронизации
    public bool AutoSyncWithEMK { get; set; } = true; // Автоматическая синхронизация с ЭМК
    public DateTime? LastEMKSync { get; set; } // Последняя синхронизация с ЭМК
    
    // Текущее местоположение (последняя GPS точка)
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }
    
    // Настройки трекинга
    public bool GPSTrackingEnabled { get; set; } = true;
    public int TrackingIntervalSeconds { get; set; } = 60; // Интервал отправки GPS точек
    
    // Связи
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<MobileVisit> Visits { get; set; } = new List<MobileVisit>();
    public ICollection<RouteOptimization> RouteOptimizations { get; set; } = new List<RouteOptimization>();
    public ICollection<GPSTrackingPoint> GPSTrackingPoints { get; set; } = new List<GPSTrackingPoint>();
}

