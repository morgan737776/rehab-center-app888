using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MobileBrigadesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;

    public MobileBrigadesController(RehabCenterDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? isActive)
    {
        try
        {
            var todayStart = DateTimeHelper.GetDateUtc(DateTime.UtcNow);
            
            var query = _context.MobileBrigades
                .Where(mb => !mb.IsDeleted)
                .Include(mb => mb.Leader)
                .Include(mb => mb.Appointments.Where(a => !a.IsDeleted && a.ScheduledDateTime >= todayStart))
                .AsQueryable();

            if (isActive.HasValue)
                query = query.Where(mb => mb.IsActive == isActive.Value);

            var brigades = await query.ToListAsync();

            var result = brigades.Select(mb =>
            {
                var todayStartLocal = todayStart;
                return new
                {
                    mb.Id,
                    mb.Name,
                    LeaderId = mb.LeaderId,
                    LeaderName = $"{mb.Leader.LastName} {mb.Leader.FirstName}",
                    mb.VehicleNumber,
                    mb.TeamMembersJson,
                    mb.IsActive,
                    UpcomingAppointments = mb.Appointments.Count,
                    TodayAppointments = mb.Appointments.Count(a => DateTimeHelper.GetDateUtc(a.ScheduledDateTime) == todayStartLocal)
                };
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении списка бригад", error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var brigade = await _context.MobileBrigades
                .Where(mb => mb.Id == id && !mb.IsDeleted)
                .Include(mb => mb.Leader)
                .Include(mb => mb.Appointments.Where(a => !a.IsDeleted))
                    .ThenInclude(a => a.Patient)
                .Include(mb => mb.Appointments)
                    .ThenInclude(a => a.Service)
                .FirstOrDefaultAsync();

            if (brigade == null)
                return NotFound(new { message = "Мобильная бригада не найдена" });

            var result = new
            {
                brigade.Id,
                brigade.Name,
                LeaderId = brigade.LeaderId,
                LeaderName = $"{brigade.Leader.LastName} {brigade.Leader.FirstName}",
                brigade.VehicleNumber,
                brigade.TeamMembersJson,
                brigade.IsActive,
                Appointments = brigade.Appointments.OrderBy(a => a.ScheduledDateTime).Select(a => new
                {
                    a.Id,
                    PatientId = a.PatientId,
                    PatientName = $"{a.Patient.LastName} {a.Patient.FirstName}",
                    ServiceName = a.Service.Name,
                    ScheduledDateTime = DateTimeHelper.ToUtc(a.ScheduledDateTime),
                    a.DurationMinutes,
                    Status = a.Status.ToString(),
                    a.LocationAddress,
                    a.LocationLatitude,
                    a.LocationLongitude
                })
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении бригады", error = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateMobileBrigadeDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var leader = await _context.Staff.FindAsync(dto.LeaderId);
            if (leader == null || leader.IsDeleted)
                return BadRequest(new { message = "Руководитель бригады не найден" });

            var brigade = new MobileBrigade
            {
                Name = dto.Name,
                LeaderId = dto.LeaderId,
                VehicleNumber = dto.VehicleNumber,
                VehicleType = dto.VehicleType,
                TeamMembersJson = dto.TeamMembersJson,
                IsActive = true,
                GPSTrackingEnabled = true,
                TrackingIntervalSeconds = 60
            };

            _context.MobileBrigades.Add(brigade);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = brigade.Id }, brigade);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при создании бригады", error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMobileBrigadeDto dto)
    {
        try
        {
            var brigade = await _context.MobileBrigades.FindAsync(id);
            if (brigade == null || brigade.IsDeleted)
                return NotFound(new { message = "Мобильная бригада не найдена" });

            if (dto.Name != null) brigade.Name = dto.Name;
            if (dto.LeaderId.HasValue)
            {
                var leader = await _context.Staff.FindAsync(dto.LeaderId.Value);
                if (leader == null || leader.IsDeleted)
                    return BadRequest(new { message = "Руководитель бригады не найден" });
                brigade.LeaderId = dto.LeaderId.Value;
            }
            if (dto.VehicleNumber != null) brigade.VehicleNumber = dto.VehicleNumber;
            if (dto.VehicleType != null) brigade.VehicleType = dto.VehicleType;
            if (dto.TeamMembersJson != null) brigade.TeamMembersJson = dto.TeamMembersJson;
            if (dto.IsActive.HasValue) brigade.IsActive = dto.IsActive.Value;
            if (dto.GPSTrackingEnabled.HasValue) brigade.GPSTrackingEnabled = dto.GPSTrackingEnabled.Value;
            if (dto.TrackingIntervalSeconds.HasValue) brigade.TrackingIntervalSeconds = dto.TrackingIntervalSeconds.Value;
            
            brigade.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(brigade);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении бригады", error = ex.Message });
        }
    }

    [HttpGet("{id}/optimize-route")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> OptimizeRoute(Guid id, [FromQuery] DateTime date)
    {
        try
        {
            var dateUtc = DateTimeHelper.ToUtc(date);
            var dateStart = DateTimeHelper.GetDateUtc(dateUtc);
            var dateEnd = dateStart.AddDays(1);

            var brigade = await _context.MobileBrigades
                .Include(mb => mb.Appointments.Where(a => !a.IsDeleted && a.ScheduledDateTime >= dateStart && a.ScheduledDateTime < dateEnd))
                    .ThenInclude(a => a.Patient)
                .Include(mb => mb.Visits.Where(v => !v.IsDeleted && v.ScheduledDateTime >= dateStart && v.ScheduledDateTime < dateEnd))
                    .ThenInclude(v => v.Patient)
                .FirstOrDefaultAsync(mb => mb.Id == id && !mb.IsDeleted);

            if (brigade == null)
                return NotFound(new { message = "Мобильная бригада не найдена" });

        // Объединяем назначения и визиты для оптимизации
        var locations = new List<(Guid Id, string Type, double Lat, double Lng, DateTime ScheduledTime, string PatientName, string Address)>();
        
        foreach (var appointment in brigade.Appointments.Where(a => a.LocationLatitude.HasValue && a.LocationLongitude.HasValue))
        {
            locations.Add((
                appointment.Id,
                "Appointment",
                appointment.LocationLatitude!.Value,
                appointment.LocationLongitude!.Value,
                appointment.ScheduledDateTime,
                $"{appointment.Patient.LastName} {appointment.Patient.FirstName}",
                appointment.LocationAddress ?? ""
            ));
        }

        foreach (var visit in brigade.Visits.Where(v => v.Status != MobileVisitStatus.Cancelled && v.Status != MobileVisitStatus.NoShow))
        {
            locations.Add((
                visit.Id,
                "Visit",
                visit.Latitude,
                visit.Longitude,
                visit.ScheduledDateTime,
                $"{visit.Patient.LastName} {visit.Patient.FirstName}",
                visit.Address
            ));
        }

            if (locations.Count == 0)
                return Ok(new
                {
                    BrigadeId = id,
                    Date = dateUtc,
                    TotalAppointments = 0,
                    EstimatedTotalTravelTimeMinutes = 0,
                    TotalDistanceKm = 0.0,
                    Route = new List<object>()
                });

        // Оптимизация маршрута (Nearest Neighbor алгоритм)
        var optimizedRoute = new List<dynamic>();
        var remainingLocations = locations.ToList();
        var currentLat = brigade.CurrentLatitude ?? (locations.First().Lat);
        var currentLng = brigade.CurrentLongitude ?? (locations.First().Lng);
        double totalDistanceKm = 0;
        
        while (remainingLocations.Count > 0)
        {
            // Находим ближайшую точку
            var nearest = remainingLocations
                .Select(loc => new
                {
                    Location = loc,
                    Distance = CalculateDistance(currentLat, currentLng, loc.Lat, loc.Lng)
                })
                .OrderBy(x => x.Distance)
                .First();

            var loc = nearest.Location;
            var distanceKm = nearest.Distance;
            totalDistanceKm += distanceKm;
            
            // Оценка времени в пути (средняя скорость 40 км/ч)
            var estimatedTravelTimeMinutes = (int)(distanceKm / 40.0 * 60);

            optimizedRoute.Add(new
            {
                Order = optimizedRoute.Count + 1,
                Id = loc.Id,
                Type = loc.Type,
                PatientName = loc.PatientName,
                Address = loc.Address,
                ScheduledTime = DateTimeHelper.ToUtc(loc.ScheduledTime),
                Latitude = loc.Lat,
                Longitude = loc.Lng,
                EstimatedTravelTimeMinutes = estimatedTravelTimeMinutes,
                DistanceKm = Math.Round(distanceKm, 2)
            });

            currentLat = loc.Lat;
            currentLng = loc.Lng;
            remainingLocations.Remove(loc);
        }

        var totalTravelTime = optimizedRoute.Sum(r => (int)(r.EstimatedTravelTimeMinutes ?? 0));

            return Ok(new
            {
                BrigadeId = id,
                BrigadeName = brigade.Name,
                Date = dateUtc,
                TotalAppointments = locations.Count,
                EstimatedTotalTravelTimeMinutes = totalTravelTime,
                TotalDistanceKm = Math.Round(totalDistanceKm, 2),
                Route = optimizedRoute
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при оптимизации маршрута", error = ex.Message });
        }
    }

    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Радиус Земли в км
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private double ToRadians(double degrees) => degrees * Math.PI / 180;
}

public class CreateMobileBrigadeDto
{
    public string Name { get; set; } = string.Empty;
    public Guid LeaderId { get; set; }
    public string? VehicleNumber { get; set; }
    public string? VehicleType { get; set; }
    public string? TeamMembersJson { get; set; }
}

public class UpdateMobileBrigadeDto
{
    public string? Name { get; set; }
    public Guid? LeaderId { get; set; }
    public string? VehicleNumber { get; set; }
    public string? VehicleType { get; set; }
    public string? TeamMembersJson { get; set; }
    public bool? IsActive { get; set; }
    public bool? GPSTrackingEnabled { get; set; }
    public int? TrackingIntervalSeconds { get; set; }
}


