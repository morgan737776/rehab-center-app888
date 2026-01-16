using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для оптимизации маршрутов мобильных бригад
/// </summary>
public interface IRouteOptimizationService
{
    Task<RouteOptimization> OptimizeRouteAsync(Guid brigadeId, DateTime scheduledDate, List<Guid> visitIds);
    Task<RouteOptimization?> OptimizeRouteForDayAsync(Guid brigadeId, DateTime date);
    double CalculateDistance(double lat1, double lon1, double lat2, double lon2);
    int EstimateTravelTime(double distanceKm, double averageSpeedKmh = 50);
}

public class RouteOptimizationService : IRouteOptimizationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RouteOptimizationService> _logger;
    private readonly IMapsService? _mapsService;
    private readonly IConfiguration? _configuration;

    public RouteOptimizationService(
        RehabCenterDbContext context,
        ILogger<RouteOptimizationService> logger,
        IMapsService? mapsService = null,
        IConfiguration? configuration = null)
    {
        _context = context;
        _logger = logger;
        _mapsService = mapsService;
        _configuration = configuration;
    }

    /// <summary>
    /// Оптимизирует маршрут для списка визитов
    /// Использует алгоритм Nearest Neighbor (ближайший сосед) для TSP
    /// </summary>
    public async Task<RouteOptimization> OptimizeRouteAsync(Guid brigadeId, DateTime scheduledDate, List<Guid> visitIds)
    {
        if (visitIds == null || visitIds.Count == 0)
            throw new ArgumentException("Список визитов не может быть пустым");

        // Загружаем визиты с координатами
        var visits = await _context.MobileVisits
            .Where(v => visitIds.Contains(v.Id) && !v.IsDeleted)
            .ToListAsync();

        if (visits.Count != visitIds.Count)
            throw new ArgumentException("Не все визиты найдены");

        // Получаем текущее местоположение бригады (или стартовую точку)
        var brigade = await _context.MobileBrigades
            .FirstOrDefaultAsync(b => b.Id == brigadeId);

        double startLat = brigade?.CurrentLatitude ?? 55.7558; // Москва по умолчанию
        double startLon = brigade?.CurrentLongitude ?? 37.6173;

        // Алгоритм Nearest Neighbor для TSP
        var optimizedRoute = OptimizeUsingNearestNeighbor(startLat, startLon, visits);
        
        // Рассчитываем метрики - используем MapsService если доступен
        double totalDistance;
        int totalDuration;

        if (_mapsService != null && optimizedRoute.Count > 1)
        {
            // Пробуем использовать реальный API для расчета расстояний
            try
            {
                var provider = _configuration?["Maps:DefaultProvider"] ?? "yandex";
                var waypoints = optimizedRoute.Skip(1).Take(optimizedRoute.Count - 2)
                    .Select(v => (v.Latitude, v.Longitude)).ToList();
                
                var routeInfo = await _mapsService.CalculateRouteWithWaypointsAsync(
                    startLat, startLon, waypoints, provider);

                if (routeInfo != null)
                {
                    totalDistance = routeInfo.DistanceKm;
                    totalDuration = routeInfo.DurationMinutes;
                }
                else
                {
                    // Fallback на расчет по прямой
                    totalDistance = CalculateRouteDistance(optimizedRoute);
                    totalDuration = EstimateTravelTime(totalDistance);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ошибка при вызове MapsService, используется расчет по прямой");
                totalDistance = CalculateRouteDistance(optimizedRoute);
                totalDuration = EstimateTravelTime(totalDistance);
            }
        }
        else
        {
            // Fallback на расчет по прямой
            totalDistance = CalculateRouteDistance(optimizedRoute);
            totalDuration = EstimateTravelTime(totalDistance);
        }

        var estimatedCost = (int)(totalDistance * 15); // Примерно 15 рублей за километр

        // Сохраняем оптимизацию
        var optimization = new RouteOptimization
        {
            MobileBrigadeId = brigadeId,
            OptimizationDate = DateTime.UtcNow,
            ScheduledDate = scheduledDate,
            VisitIdsJson = System.Text.Json.JsonSerializer.Serialize(visitIds),
            OptimizedRouteJson = System.Text.Json.JsonSerializer.Serialize(optimizedRoute.Select(v => new
            {
                v.Id,
                v.Address,
                v.Latitude,
                v.Longitude,
                v.ScheduledDateTime
            })),
            TotalDistanceKm = totalDistance,
            TotalDurationMinutes = totalDuration,
            EstimatedCost = estimatedCost,
            Status = RouteOptimizationStatus.Optimized,
            AlgorithmUsed = "NearestNeighbor",
            EfficiencyScore = CalculateEfficiencyScore(visits.Count, optimizedRoute.Count),
            VisitsCount = visits.Count,
            OptimizedVisitsCount = optimizedRoute.Count
        };

        _context.RouteOptimizations.Add(optimization);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Route optimized for brigade {brigadeId}: {totalDistance:F2} km, {totalDuration} min, {optimizedRoute.Count} visits");

        return optimization;
    }

    /// <summary>
    /// Автоматически оптимизирует маршрут для всех визитов бригады на указанную дату
    /// </summary>
    public async Task<RouteOptimization?> OptimizeRouteForDayAsync(Guid brigadeId, DateTime date)
    {
        var visitIds = await _context.MobileVisits
            .Where(v => v.MobileBrigadeId == brigadeId 
                && !v.IsDeleted 
                && v.ScheduledDateTime.Date == date.Date
                && v.Status != MobileVisitStatus.Completed
                && v.Status != MobileVisitStatus.Cancelled)
            .Select(v => v.Id)
            .ToListAsync();

        if (visitIds.Count == 0)
            return null;

        return await OptimizeRouteAsync(brigadeId, date, visitIds);
    }

    /// <summary>
    /// Рассчитывает расстояние между двумя точками (формула Haversine)
    /// </summary>
    public double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Радиус Земли в километрах
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    /// <summary>
    /// Оценивает время в пути
    /// </summary>
    public int EstimateTravelTime(double distanceKm, double averageSpeedKmh = 50)
    {
        return (int)Math.Ceiling((distanceKm / averageSpeedKmh) * 60); // В минутах
    }

    /// <summary>
    /// Оптимизирует маршрут используя алгоритм Nearest Neighbor
    /// </summary>
    private List<MobileVisit> OptimizeUsingNearestNeighbor(double startLat, double startLon, List<MobileVisit> visits)
    {
        if (visits.Count == 0)
            return new List<MobileVisit>();

        var optimized = new List<MobileVisit>();
        var remaining = new List<MobileVisit>(visits);
        double currentLat = startLat;
        double currentLon = startLon;

        while (remaining.Count > 0)
        {
            // Находим ближайший визит
            MobileVisit? nearest = null;
            double minDistance = double.MaxValue;

            foreach (var visit in remaining)
            {
                var distance = CalculateDistance(currentLat, currentLon, visit.Latitude, visit.Longitude);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearest = visit;
                }
            }

            if (nearest != null)
            {
                optimized.Add(nearest);
                remaining.Remove(nearest);
                currentLat = nearest.Latitude;
                currentLon = nearest.Longitude;
            }
        }

        return optimized;
    }

    /// <summary>
    /// Рассчитывает общее расстояние маршрута
    /// </summary>
    private double CalculateRouteDistance(List<MobileVisit> route)
    {
        if (route.Count <= 1)
            return 0;

        double totalDistance = 0;
        for (int i = 0; i < route.Count - 1; i++)
        {
            totalDistance += CalculateDistance(
                route[i].Latitude, route[i].Longitude,
                route[i + 1].Latitude, route[i + 1].Longitude
            );
        }

        return totalDistance;
    }

    /// <summary>
    /// Рассчитывает оценку эффективности маршрута (0-1)
    /// </summary>
    private double CalculateEfficiencyScore(int totalVisits, int optimizedVisits)
    {
        if (totalVisits == 0)
            return 0;
        
        // Базовая оценка на основе количества оптимизированных визитов
        return Math.Min(1.0, optimizedVisits / (double)totalVisits);
    }

    private double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}

