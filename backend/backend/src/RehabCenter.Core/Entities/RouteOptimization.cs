namespace RehabCenter.Core.Entities;

/// <summary>
/// Оптимизация маршрута для мобильной бригады
/// </summary>
public class RouteOptimization : BaseEntity
{
    public Guid MobileBrigadeId { get; set; }
    public MobileBrigade MobileBrigade { get; set; } = null!;
    
    public DateTime OptimizationDate { get; set; }
    public DateTime? ScheduledDate { get; set; } // Дата для которой оптимизирован маршрут
    
    // Визиты в маршруте
    public string VisitIdsJson { get; set; } = string.Empty; // JSON массив Guid визитов
    
    // Результат оптимизации
    public string OptimizedRouteJson { get; set; } = string.Empty; // JSON с оптимальным маршрутом
    public double TotalDistanceKm { get; set; }
    public int TotalDurationMinutes { get; set; }
    public int EstimatedCost { get; set; } // Оценка затрат (топливо, время)
    
    // Статус
    public RouteOptimizationStatus Status { get; set; }
    public string? AlgorithmUsed { get; set; } // Использованный алгоритм (TSP, NearestNeighbor, etc.)
    
    // Метрики эффективности
    public double? EfficiencyScore { get; set; } // Оценка эффективности (0-1)
    public int VisitsCount { get; set; }
    public int OptimizedVisitsCount { get; set; } // Сколько визитов удалось оптимизировать
}

public enum RouteOptimizationStatus
{
    Pending,        // Ожидает оптимизации
    Optimized,      // Оптимизирован
    Applied,        // Применен
    Cancelled,      // Отменен
    Failed          // Ошибка оптимизации
}

/// <summary>
/// GPS точка трекинга бригады
/// </summary>
public class GPSTrackingPoint : BaseEntity
{
    public Guid MobileBrigadeId { get; set; }
    public MobileBrigade MobileBrigade { get; set; } = null!;
    
    public Guid? VisitId { get; set; }
    public MobileVisit? Visit { get; set; }
    
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    // Дополнительные данные
    public double? SpeedKmh { get; set; }
    public double? AccuracyMeters { get; set; }
    public double? AltitudeMeters { get; set; }
    public double? Heading { get; set; } // Направление движения
    
    // Статус
    public bool IsActive { get; set; } = true; // Активная точка или архивная
}






