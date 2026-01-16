using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.API.Services;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MapsController : ControllerBase
{
    private readonly IMapsService _mapsService;
    private readonly ILogger<MapsController> _logger;

    public MapsController(
        IMapsService mapsService,
        ILogger<MapsController> logger)
    {
        _mapsService = mapsService;
        _logger = logger;
    }

    /// <summary>
    /// Рассчитать маршрут между двумя точками
    /// </summary>
    [HttpGet("route")]
    public async Task<IActionResult> CalculateRoute(
        [FromQuery] double originLat,
        [FromQuery] double originLon,
        [FromQuery] double destLat,
        [FromQuery] double destLon,
        [FromQuery] string provider = "yandex")
    {
        try
        {
            var routeInfo = await _mapsService.CalculateRouteAsync(originLat, originLon, destLat, destLon, provider);
            
            if (routeInfo == null)
                return NotFound(new { message = "Не удалось рассчитать маршрут" });

            return Ok(new
            {
                routeInfo.DistanceKm,
                routeInfo.DistanceMeters,
                routeInfo.DurationMinutes,
                routeInfo.DurationSeconds,
                routeInfo.Polyline
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при расчете маршрута");
            return StatusCode(500, new { message = "Ошибка при расчете маршрута", error = ex.Message });
        }
    }

    /// <summary>
    /// Рассчитать маршрут с промежуточными точками
    /// </summary>
    [HttpPost("route/waypoints")]
    public async Task<IActionResult> CalculateRouteWithWaypoints(
        [FromBody] CalculateRouteWithWaypointsDto dto,
        [FromQuery] string provider = "yandex")
    {
        try
        {
            var waypoints = dto.Waypoints.Select(w => (w.Lat, w.Lon)).ToList();
            var routeInfo = await _mapsService.CalculateRouteWithWaypointsAsync(
                dto.OriginLat, dto.OriginLon, waypoints, provider);

            if (routeInfo == null)
                return NotFound(new { message = "Не удалось рассчитать маршрут" });

            return Ok(new
            {
                routeInfo.DistanceKm,
                routeInfo.DistanceMeters,
                routeInfo.DurationMinutes,
                routeInfo.DurationSeconds,
                routeInfo.Polyline
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при расчете маршрута с промежуточными точками");
            return StatusCode(500, new { message = "Ошибка при расчете маршрута", error = ex.Message });
        }
    }

    /// <summary>
    /// Геокодирование: адрес -> координаты
    /// </summary>
    [HttpGet("geocode")]
    public async Task<IActionResult> Geocode(
        [FromQuery] string address,
        [FromQuery] string provider = "yandex")
    {
        try
        {
            var result = await _mapsService.GeocodeAsync(address, provider);

            if (result == null)
                return NotFound(new { message = "Адрес не найден" });

            return Ok(new
            {
                result.Latitude,
                result.Longitude,
                result.FormattedAddress
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при геокодировании");
            return StatusCode(500, new { message = "Ошибка при геокодировании", error = ex.Message });
        }
    }

    /// <summary>
    /// Обратное геокодирование: координаты -> адрес
    /// </summary>
    [HttpGet("reverse-geocode")]
    public async Task<IActionResult> ReverseGeocode(
        [FromQuery] double lat,
        [FromQuery] double lon,
        [FromQuery] string provider = "yandex")
    {
        try
        {
            var address = await _mapsService.ReverseGeocodeAsync(lat, lon, provider);

            if (string.IsNullOrEmpty(address))
                return NotFound(new { message = "Адрес не найден для указанных координат" });

            return Ok(new { Address = address });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обратном геокодировании");
            return StatusCode(500, new { message = "Ошибка при обратном геокодировании", error = ex.Message });
        }
    }
}

public class CalculateRouteWithWaypointsDto
{
    public double OriginLat { get; set; }
    public double OriginLon { get; set; }
    public List<WaypointDto> Waypoints { get; set; } = new List<WaypointDto>();
}

public class WaypointDto
{
    public double Lat { get; set; }
    public double Lon { get; set; }
}






