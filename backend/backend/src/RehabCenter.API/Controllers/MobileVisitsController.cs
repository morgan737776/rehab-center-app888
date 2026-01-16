using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.API.Services;
using RehabCenter.API.Helpers;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/mobile-visits")]
[Authorize]
public class MobileVisitsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ISignalRService? _signalRService;
    private readonly ILogger<MobileVisitsController> _logger;

    public MobileVisitsController(
        RehabCenterDbContext context,
        ILogger<MobileVisitsController> logger,
        ISignalRService? signalRService = null)
    {
        _context = context;
        _logger = logger;
        _signalRService = signalRService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? brigadeId, 
        [FromQuery] Guid? patientId, 
        [FromQuery] DateTime? dateFrom, 
        [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
            var query = _context.MobileVisits
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(v => !v.IsDeleted)
                .AsQueryable();

            if (brigadeId.HasValue)
                query = query.Where(v => v.MobileBrigadeId == brigadeId.Value);

            if (patientId.HasValue)
                query = query.Where(v => v.PatientId == patientId.Value);

            if (dateFrom.HasValue)
            {
                var dateFromUtc = DateTimeHelper.ToUtc(dateFrom.Value);
                query = query.Where(v => v.ScheduledDateTime >= dateFromUtc);
            }

            if (dateTo.HasValue)
            {
                var dateToUtc = DateTimeHelper.ToUtc(dateTo.Value).AddDays(1);
                query = query.Where(v => v.ScheduledDateTime < dateToUtc);
            }

            var totalCount = await query.CountAsync();

            var visits = await query
                .OrderByDescending(v => v.ScheduledDateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(v => new
            {
                v.Id,
                MobileBrigadeId = v.MobileBrigadeId,
                MobileBrigadeName = v.MobileBrigade.Name,
                    LeaderName = v.MobileBrigade.Leader != null ? $"{v.MobileBrigade.Leader.LastName} {v.MobileBrigade.Leader.FirstName}" : null,
                PatientId = v.PatientId,
                PatientName = $"{v.Patient.LastName} {v.Patient.FirstName}",
                v.Address,
                    v.ScheduledDateTime,
                    v.ActualStartTime,
                    v.ActualEndTime,
                    v.Status,
                    ServicesCount = v.VisitServices.Count(vs => !vs.IsDeleted)
                })
                .ToListAsync();

            var result = new
            {
                data = visits,
                totalCount,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            // Возвращаем пустой список вместо 500, чтобы UI продолжал работать
            _logger.LogWarning(ex, "Ошибка при получении списка визитов, возвращаем пустой список");
            return Ok(Enumerable.Empty<object>());
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var visit = await _context.MobileVisits
                .AsNoTracking() // Оптимизация: read-only запрос
                .Where(v => v.Id == id && !v.IsDeleted)
                .Include(v => v.MobileBrigade)
                    .ThenInclude(b => b.Leader)
                .Include(v => v.Patient)
                .Include(v => v.Appointment)
                .Include(v => v.VisitServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.VisitServices)
                    .ThenInclude(vs => vs.Staff)
                .Include(v => v.VisitReport)
                    .ThenInclude(r => r!.MediaFiles)
                .AsSplitQuery() // Оптимизация: разделение запросов
                .FirstOrDefaultAsync();

            if (visit == null)
                return NotFound(new { message = "Визит не найден" });

            var result = new
            {
                visit.Id,
                MobileBrigadeId = visit.MobileBrigadeId,
                MobileBrigadeName = visit.MobileBrigade.Name,
                LeaderId = visit.MobileBrigade.LeaderId,
                LeaderName = $"{visit.MobileBrigade.Leader.LastName} {visit.MobileBrigade.Leader.FirstName}",
                PatientId = visit.PatientId,
                PatientName = $"{visit.Patient.LastName} {visit.Patient.FirstName}",
                AppointmentId = visit.AppointmentId,
                visit.Address,
                visit.Latitude,
                visit.Longitude,
                ScheduledDateTime = DateTimeHelper.ToUtc(visit.ScheduledDateTime),
                ActualStartTime = visit.ActualStartTime.HasValue ? DateTimeHelper.ToUtc(visit.ActualStartTime.Value) : (DateTime?)null,
                ActualEndTime = visit.ActualEndTime.HasValue ? DateTimeHelper.ToUtc(visit.ActualEndTime.Value) : (DateTime?)null,
                Status = visit.Status.ToString(),
                visit.RouteJson,
                visit.DistanceKm,
                visit.EstimatedDurationMinutes,
                visit.ActualDurationMinutes,
                VisitServices = visit.VisitServices.Select(vs => new
                {
                    vs.Id,
                    ServiceId = vs.ServiceId,
                    ServiceName = vs.Service.Name,
                    StaffId = vs.StaffId,
                    StaffName = vs.Staff != null ? $"{vs.Staff.LastName} {vs.Staff.FirstName}" : null,
                    StartedAt = vs.StartedAt.HasValue ? DateTimeHelper.ToUtc(vs.StartedAt.Value) : (DateTime?)null,
                    CompletedAt = vs.CompletedAt.HasValue ? DateTimeHelper.ToUtc(vs.CompletedAt.Value) : (DateTime?)null,
                    vs.DurationMinutes,
                    vs.Notes,
                    vs.Results
                }),
                VisitReport = visit.VisitReport != null ? new
                {
                    visit.VisitReport.Id,
                    visit.VisitReport.ReportText,
                    ReportDate = DateTimeHelper.ToUtc(visit.VisitReport.ReportDate),
                    StaffSignatureDate = visit.VisitReport.StaffSignatureDate.HasValue 
                        ? DateTimeHelper.ToUtc(visit.VisitReport.StaffSignatureDate.Value) 
                        : (DateTime?)null,
                    PatientSignatureDate = visit.VisitReport.PatientSignatureDate.HasValue 
                        ? DateTimeHelper.ToUtc(visit.VisitReport.PatientSignatureDate.Value) 
                        : (DateTime?)null,
                    visit.VisitReport.Recommendations,
                    visit.VisitReport.SyncedToEMK,
                    SyncedToEMKDate = visit.VisitReport.SyncedToEMKDate.HasValue 
                        ? DateTimeHelper.ToUtc(visit.VisitReport.SyncedToEMKDate.Value) 
                        : (DateTime?)null,
                    MediaFilesCount = visit.VisitReport.MediaFiles.Count
                } : null,
                visit.Notes,
                visit.CancellationReason
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении визита", error = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> Create([FromBody] CreateMobileVisitDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var brigade = await _context.MobileBrigades
                .Include(b => b.TeamMembers.Where(tm => tm.IsActive && !tm.IsDeleted))
                    .ThenInclude(tm => tm.Staff)
                .FirstOrDefaultAsync(b => b.Id == dto.MobileBrigadeId && !b.IsDeleted);

            if (brigade == null)
                return BadRequest(new { message = "Мобильная бригада не найдена" });

            // Если передан ExternalEMKId, синхронизируем пациента из ЭМК
            Patient patient;
            if (!string.IsNullOrEmpty(dto.ExternalEMKId))
            {
                // Импортируем сервис ЭМК через DI
                var emkService = HttpContext.RequestServices.GetService<IEMKService>();
                if (emkService != null)
                {
                    patient = await emkService.SyncPatientFromEMKAsync(dto.ExternalEMKId);
                    if (patient == null)
                        return BadRequest(new { message = "Не удалось синхронизировать пациента из ЭМК" });
                }
                else
                {
                    return BadRequest(new { message = "Сервис синхронизации с ЭМК недоступен" });
                }
            }
            else
            {
                patient = await _context.Patients
                    .FirstOrDefaultAsync(p => p.Id == dto.PatientId && !p.IsDeleted);

                if (patient == null)
                    return BadRequest(new { message = "Пациент не найден" });
            }

            // Определяем адрес и координаты
            string visitAddress = dto.Address;
            double latitude = dto.Latitude;
            double longitude = dto.Longitude;

            // Если адрес не указан, используем адрес из ЭМК
            if (string.IsNullOrEmpty(visitAddress) && !string.IsNullOrEmpty(patient.Address))
            {
                visitAddress = patient.Address;
                latitude = patient.AddressLatitude ?? latitude;
                longitude = patient.AddressLongitude ?? longitude;
            }

            // Если координаты не указаны, но есть адрес, геокодируем
            if ((latitude == 0 || longitude == 0) && !string.IsNullOrEmpty(visitAddress))
            {
                var mapsService = HttpContext.RequestServices.GetService<IMapsService>();
                if (mapsService != null)
                {
                    try
                    {
                        var geocodeResult = await mapsService.GeocodeAsync(visitAddress);
                        if (geocodeResult != null)
                        {
                            latitude = geocodeResult.Latitude;
                            longitude = geocodeResult.Longitude;
                            
                            // Обновляем координаты в карточке пациента
                            if (patient.AddressLatitude == null || patient.AddressLongitude == null)
                            {
                                patient.AddressLatitude = latitude;
                                patient.AddressLongitude = longitude;
                                await _context.SaveChangesAsync();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Логируем, но не прерываем создание визита
                        _logger.LogWarning(ex, "Ошибка геокодирования адреса для визита");
                    }
                }
            }

            // Определяем курс реабилитации, если не указан явно
            Guid? courseId = dto.RehabilitationCourseId;
            if (!courseId.HasValue)
            {
                // Ищем активный мобильный курс для этого пациента
                var activeCourse = await _context.RehabilitationCourses
                    .Where(c => c.PatientId == patient.Id && 
                                !c.IsDeleted && 
                                c.FormType == RehabFormType.Mobile &&
                                c.Status == CourseStatus.Active &&
                                (c.EndDate == null || c.EndDate > DateTime.UtcNow))
                    .OrderByDescending(c => c.StartDate)
                    .FirstOrDefaultAsync();
                
                courseId = activeCourse?.Id;
            }

            var visit = new MobileVisit
            {
                MobileBrigadeId = dto.MobileBrigadeId,
                PatientId = patient.Id,
                AppointmentId = dto.AppointmentId,
                RehabilitationCourseId = courseId,
                Address = visitAddress,
                Latitude = latitude,
                Longitude = longitude,
                ScheduledDateTime = DateTimeHelper.ToUtc(dto.ScheduledDateTime),
                Status = MobileVisitStatus.Scheduled,
                Notes = dto.Notes
            };

            _context.MobileVisits.Add(visit);
            await _context.SaveChangesAsync();

            // Автоматическая синхронизация с ЭМК, если включена
            if (brigade.AutoSyncWithEMK)
            {
                var emkService = HttpContext.RequestServices.GetService<IEMKService>();
                if (emkService != null)
                {
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await emkService.SyncVisitToEMKAsync(visit.Id);
                            brigade.LastEMKSync = DateTime.UtcNow;
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Ошибка автоматической синхронизации визита {VisitId} с ЭМК", visit.Id);
                        }
                    });
                }
            }

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.NotificationSentToGroupAsync("notifications-staff", new
                {
                    type = "info",
                    title = "Новый визит запланирован",
                    message = $"Бригада {brigade.Name} запланирована к пациенту {patient.LastName} {patient.FirstName}",
                    visitId = visit.Id.ToString(),
                    brigadeId = brigade.Id.ToString()
                });
            }

            return CreatedAtAction(nameof(GetById), new { id = visit.Id }, new
            {
                visit.Id,
                PatientId = patient.Id,
                PatientName = $"{patient.LastName} {patient.FirstName}",
                Address = visitAddress,
                Latitude = latitude,
                Longitude = longitude,
                ScheduledDateTime = DateTimeHelper.ToUtc(visit.ScheduledDateTime),
                Status = visit.Status.ToString()
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при создании визита", error = ex.Message });
        }
    }

    [HttpPut("{id}/status")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateVisitStatusDto dto)
    {
        try
        {
            var visit = await _context.MobileVisits
                .Include(v => v.MobileBrigade)
                .Include(v => v.Patient)
                .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

            if (visit == null)
                return NotFound(new { message = "Визит не найден" });

            var oldStatus = visit.Status;
            visit.Status = dto.Status;

            var nowUtc = DateTime.UtcNow;

            // Обновляем временные метки в зависимости от статуса
            switch (dto.Status)
            {
                case MobileVisitStatus.InRoute:
                    // Визит начался (бригада в пути)
                    break;
                case MobileVisitStatus.Arrived:
                case MobileVisitStatus.InProgress:
                    // Бригада прибыла или начата работа
                    if (!visit.ActualStartTime.HasValue)
                        visit.ActualStartTime = nowUtc;
                    break;
                case MobileVisitStatus.Completed:
                    // Визит завершен
                    if (!visit.ActualEndTime.HasValue)
                        visit.ActualEndTime = nowUtc;
                    if (visit.ActualStartTime.HasValue && visit.ActualEndTime.HasValue)
                        visit.ActualDurationMinutes = (int)(visit.ActualEndTime.Value - visit.ActualStartTime.Value).TotalMinutes;
                    break;
                case MobileVisitStatus.Cancelled:
                    visit.CancellationReason = dto.CancellationReason;
                    break;
            }

            await _context.SaveChangesAsync();

            // Отправляем уведомление об изменении статуса через SignalR
            if (_signalRService != null)
            {
                await _signalRService.NotificationSentToGroupAsync("notifications-staff", new
                {
                    type = "info",
                    title = "Статус визита изменен",
                    message = $"Визит к пациенту {visit.Patient.LastName} {visit.Patient.FirstName}: {oldStatus} → {dto.Status}",
                    visitId = visit.Id.ToString(),
                    status = dto.Status.ToString()
                });

                // Отправляем обновление GPS трекинга
                await _signalRService.BrigadeLocationUpdatedAsync(
                    visit.MobileBrigadeId.ToString(),
                    visit.Latitude,
                    visit.Longitude,
                    dto.Status.ToString()
                );
            }

            return Ok(new
            {
                visit.Id,
                Status = visit.Status.ToString(),
                ActualStartTime = visit.ActualStartTime.HasValue ? DateTimeHelper.ToUtc(visit.ActualStartTime.Value) : (DateTime?)null,
                ActualEndTime = visit.ActualEndTime.HasValue ? DateTimeHelper.ToUtc(visit.ActualEndTime.Value) : (DateTime?)null
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении статуса визита", error = ex.Message });
        }
    }

    [HttpPost("{id}/gps")]
    [Authorize]
    public async Task<IActionResult> UpdateGPSLocation(Guid id, [FromBody] UpdateGPSLocationDto dto)
    {
        try
        {
            var visit = await _context.MobileVisits
                .Include(v => v.MobileBrigade)
                .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

            if (visit == null)
                return NotFound(new { message = "Визит не найден" });

            var nowUtc = DateTime.UtcNow;

            // Создаем GPS точку трекинга
            var trackingPoint = new GPSTrackingPoint
            {
                MobileBrigadeId = visit.MobileBrigadeId,
                VisitId = visit.Id,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                Timestamp = nowUtc,
                SpeedKmh = dto.SpeedKmh,
                AccuracyMeters = dto.AccuracyMeters,
                AltitudeMeters = dto.AltitudeMeters,
                Heading = dto.Heading
            };

            _context.GPSTrackingPoints.Add(trackingPoint);

            // Обновляем текущее местоположение бригады
            visit.MobileBrigade.CurrentLatitude = dto.Latitude;
            visit.MobileBrigade.CurrentLongitude = dto.Longitude;
            visit.MobileBrigade.LastLocationUpdate = nowUtc;

            // Обновляем маршрут визита если он в пути
            if (visit.Status == MobileVisitStatus.InRoute || visit.Status == MobileVisitStatus.Arrived)
            {
                var routePoints = new List<object>();
                if (!string.IsNullOrEmpty(visit.RouteJson))
                {
                    try
                    {
                        routePoints = System.Text.Json.JsonSerializer.Deserialize<List<object>>(visit.RouteJson) ?? new List<object>();
                    }
                    catch { }
                }
                routePoints.Add(new { Latitude = dto.Latitude, Longitude = dto.Longitude, Timestamp = nowUtc });
                visit.RouteJson = System.Text.Json.JsonSerializer.Serialize(routePoints);
            }

            await _context.SaveChangesAsync();

            // Отправляем обновление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.BrigadeLocationUpdatedAsync(
                    visit.MobileBrigadeId.ToString(),
                    dto.Latitude,
                    dto.Longitude,
                    visit.Status.ToString()
                );
            }

            return Ok(new { Message = "GPS координаты обновлены", TrackingPointId = trackingPoint.Id });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении GPS координат", error = ex.Message });
        }
    }

    [HttpGet("{id}/route")]
    [Authorize]
    public async Task<IActionResult> GetRoute(Guid id)
    {
        try
        {
            var visit = await _context.MobileVisits
                .Where(v => v.Id == id && !v.IsDeleted)
                .Select(v => new { v.RouteJson, v.Status })
                .FirstOrDefaultAsync();

            if (visit == null)
                return NotFound(new { message = "Визит не найден" });

            var routePoints = new List<object>();
            if (!string.IsNullOrEmpty(visit.RouteJson))
            {
                try
                {
                    routePoints = System.Text.Json.JsonSerializer.Deserialize<List<object>>(visit.RouteJson) ?? new List<object>();
                }
                catch { }
            }

            return Ok(new
            {
                VisitId = id,
                Status = visit.Status.ToString(),
                RoutePoints = routePoints
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении маршрута", error = ex.Message });
        }
    }
}

public class CreateMobileVisitDto
{
    public Guid MobileBrigadeId { get; set; }
    
    // Можно указать либо PatientId, либо ExternalEMKId для синхронизации из ЭМК
    public Guid? PatientId { get; set; }
    public string? ExternalEMKId { get; set; }
    
    public Guid? AppointmentId { get; set; }
    public Guid? RehabilitationCourseId { get; set; } // Связь с курсом реабилитации (если не указан, берется активный мобильный курс)
    public string? Address { get; set; } // Если не указан, берется из ЭМК
    public double Latitude { get; set; } // Если не указан, геокодируется из адреса
    public double Longitude { get; set; } // Если не указан, геокодируется из адреса
    public DateTime ScheduledDateTime { get; set; }
    public string? Notes { get; set; }
}

public class UpdateVisitStatusDto
{
    public MobileVisitStatus Status { get; set; }
    public string? CancellationReason { get; set; }
}

public class UpdateGPSLocationDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? SpeedKmh { get; set; }
    public double? AccuracyMeters { get; set; }
    public double? AltitudeMeters { get; set; }
    public double? Heading { get; set; }
}
