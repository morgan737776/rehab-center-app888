using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Core.Enums;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BedsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ISignalRService? _signalRService;
    private readonly ILogger<BedsController> _logger;
    private readonly IEncounterService? _encounterService;
    private readonly IConfiguration? _configuration;

    public BedsController(
        RehabCenterDbContext context,
        ISignalRService? signalRService = null,
        ILogger<BedsController>? logger = null,
        IEncounterService? encounterService = null,
        IConfiguration? configuration = null)
    {
        _context = context;
        _signalRService = signalRService;
        _logger = logger ?? NullLogger<BedsController>.Instance;
        _encounterService = encounterService;
        _configuration = configuration;
    }

    [HttpGet("wards")]
    public async Task<IActionResult> GetWards()
    {
        try
        {
            var wards = await _context.Wards
                .Where(w => !w.IsDeleted)
                .Include(w => w.Beds.Where(b => !b.IsDeleted))
                    .ThenInclude(b => b.Occupancies.Where(bo => !bo.IsDeleted && bo.DischargeDate == null))
                        .ThenInclude(bo => bo.Patient)
                .AsSplitQuery() // Разделяем запросы, чтобы избежать проблем с RowVersion
                .ToListAsync();

            var result = wards.Select(w => new
            {
                id = w.Id,
                name = w.Name,
                description = w.Description,
                capacity = w.Capacity,
                floor = w.Floor,
                building = w.Building,
                totalBeds = w.Beds.Count,
                occupiedBeds = w.Beds.Count(b => b.Status == Core.Enums.BedStatus.Occupied),
                availableBeds = w.Beds.Count(b => b.Status == Core.Enums.BedStatus.Available),
                beds = w.Beds.Select(b => new
                {
                    id = b.Id,
                    bedNumber = b.BedNumber,
                    status = b.Status.ToString(),
                    currentOccupancy = b.Occupancies
                        .Where(bo => !bo.IsDeleted && bo.DischargeDate == null)
                        .Select(bo => new
                        {
                            patientId = bo.PatientId,
                            patientName = bo.Patient != null ? $"{bo.Patient.LastName} {bo.Patient.FirstName}" : null,
                            admissionDate = bo.AdmissionDate,
                            plannedDischargeDate = bo.PlannedDischargeDate,
                        })
                        .FirstOrDefault()
                })
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка получения палат");
            return StatusCode(500, new { message = "Ошибка получения палат", error = ex.Message });
        }
    }

    [HttpPost("wards")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreateWard([FromBody] CreateWardDto dto)
    {
        try
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(new { message = "Название палаты обязательно" });

            var capacity = Math.Max(1, dto.Capacity); // Минимум 1 койка

            // Создаём палату
            var ward = new Core.Entities.Ward
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                Capacity = capacity,
                Floor = dto.Floor?.Trim(),
                Building = dto.Building?.Trim(),
                IsActive = dto.IsActive ?? true
            };

            _context.Wards.Add(ward);
            await _context.SaveChangesAsync();

            // СРАЗУ создаём все койки
            var bedsToCreate = new List<Core.Entities.Bed>(capacity);
            var wardName = string.IsNullOrWhiteSpace(ward.Name) ? "Палата" : ward.Name;
            
            for (int i = 1; i <= capacity; i++)
            {
                bedsToCreate.Add(new Core.Entities.Bed
                {
                    WardId = ward.Id,
                    BedNumber = $"{wardName}-{i}",
                    Status = Core.Enums.BedStatus.Available
                });
            }

            _context.Beds.AddRange(bedsToCreate);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                id = ward.Id,
                name = ward.Name,
                description = ward.Description,
                capacity = ward.Capacity,
                floor = ward.Floor,
                building = ward.Building,
                isActive = ward.IsActive,
                bedsCreated = bedsToCreate.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка создания палаты");
            return StatusCode(500, new { message = "Ошибка создания палаты", error = ex.Message });
        }
    }

    [HttpPut("wards/{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateWard(Guid id, [FromBody] UpdateWardDto dto)
    {
        try
        {
            var ward = await _context.Wards
                .FirstOrDefaultAsync(w => w.Id == id && !w.IsDeleted);
            
            if (ward == null)
                return NotFound(new { message = "Палата не найдена" });

            // Обновляем данные палаты
            if (dto.Name != null) ward.Name = dto.Name.Trim();
            if (dto.Description != null) ward.Description = dto.Description.Trim();
            if (dto.Floor != null) ward.Floor = dto.Floor.Trim();
            if (dto.Building != null) ward.Building = dto.Building.Trim();
            if (dto.IsActive.HasValue) ward.IsActive = dto.IsActive.Value;

            var oldCapacity = ward.Capacity;
            if (dto.Capacity.HasValue)
            {
                ward.Capacity = Math.Max(1, dto.Capacity.Value);
            }

            ward.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // ПРОСТАЯ ЛОГИКА: дозаполняем недостающие койки
            var existingBedsCount = await _context.Beds
                .CountAsync(b => b.WardId == ward.Id && !b.IsDeleted);
            
            var requiredBeds = ward.Capacity;
            var bedsToCreate = requiredBeds - existingBedsCount;

            if (bedsToCreate > 0)
            {
                var wardName = string.IsNullOrWhiteSpace(ward.Name) ? "Палата" : ward.Name;
                var newBeds = new List<Core.Entities.Bed>(bedsToCreate);
                
                for (int i = existingBedsCount + 1; i <= requiredBeds; i++)
                {
                    newBeds.Add(new Core.Entities.Bed
                    {
                        WardId = ward.Id,
                        BedNumber = $"{wardName}-{i}",
                        Status = Core.Enums.BedStatus.Available
                    });
                }

                _context.Beds.AddRange(newBeds);
                await _context.SaveChangesAsync();
            }

            return Ok(new
            {
                id = ward.Id,
                name = ward.Name,
                description = ward.Description,
                capacity = ward.Capacity,
                floor = ward.Floor,
                building = ward.Building,
                isActive = ward.IsActive,
                bedsCreated = bedsToCreate > 0 ? bedsToCreate : 0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обновления палаты");
            return StatusCode(500, new { message = "Ошибка обновления палаты", error = ex.Message });
        }
    }

    [HttpPost("{bedId}/admit")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> AdmitPatient(Guid bedId, [FromBody] AdmitPatientDto dto)
    {
        try
        {
            var bed = await _context.Beds
                .Include(b => b.Ward)
                .FirstOrDefaultAsync(b => b.Id == bedId && !b.IsDeleted);

            if (bed == null)
                return NotFound(new { message = "Койка не найдена" });

            if (bed.Status != Core.Enums.BedStatus.Available)
                return BadRequest(new { message = "Койка недоступна" });

            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == dto.PatientId && !p.IsDeleted);

            if (patient == null)
                return NotFound(new { message = "Пациент не найден" });

            var existingOccupancy = await _context.BedOccupancies
                .FirstOrDefaultAsync(bo => bo.PatientId == dto.PatientId && !bo.IsDeleted && bo.DischargeDate == null);

            if (existingOccupancy != null)
                return BadRequest(new { message = "Пациент уже заселен на другую койку" });

            var occupancy = new Core.Entities.BedOccupancy
            {
                BedId = bedId,
                PatientId = dto.PatientId,
                AdmissionDate = dto.AdmissionDate ?? DateTime.UtcNow,
                PlannedDischargeDate = dto.PlannedDischargeDate,
                AdmissionReason = dto.AdmissionReason
            };

            bed.Status = Core.Enums.BedStatus.Occupied;
            _context.BedOccupancies.Add(occupancy);
            await _context.SaveChangesAsync();

            // ⭐ ИНТЕГРАЦИЯ С ЕМИАС: Автоматическое создание Encounter при госпитализации
            if (_encounterService != null && _configuration != null)
            {
                try
                {
                    var autoCreateEncounter = _configuration.GetValue<bool>("Clinical:AutoCreateEncounterFromBedOccupancy", true);
                    
                    if (autoCreateEncounter)
                    {
                        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                            ?? User.FindFirst("sub")?.Value 
                            ?? Guid.Empty.ToString();
                        
                        if (Guid.TryParse(userId, out var userIdGuid))
                        {
                            var encounterDto = new CreateEncounterDto
                            {
                                PatientId = occupancy.PatientId,
                                StartTime = occupancy.AdmissionDate,
                                Type = EncounterType.Hospitalization,
                                Class = EncounterClass.Inpatient,
                                BedOccupancyId = occupancy.Id,
                                ChiefComplaint = occupancy.AdmissionReason
                            };
                            
                            await _encounterService.CreateAsync(encounterDto, userIdGuid);
                            
                            _logger.LogInformation("Auto-created Encounter for BedOccupancy {BedOccupancyId}", occupancy.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Логируем ошибку, но не прерываем заселение
                    _logger.LogWarning(ex, "Failed to auto-create Encounter for BedOccupancy {BedOccupancyId}", occupancy.Id);
                }
            }

            return Ok(new { message = "Пациент успешно заселен", occupancy });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при заселении пациента", error = ex.Message });
        }
    }

    [HttpPost("{bedId}/discharge")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> DischargePatient(Guid bedId, [FromBody] DischargePatientDto dto)
    {
        try
        {
            var bed = await _context.Beds
                .Include(b => b.Ward)
                .Include(b => b.Occupancies.Where(bo => !bo.IsDeleted && bo.DischargeDate == null))
                    .ThenInclude(bo => bo.Patient)
                .FirstOrDefaultAsync(b => b.Id == bedId && !b.IsDeleted);

            if (bed == null)
                return NotFound(new { message = "Койка не найдена" });

            var occupancy = bed.Occupancies.FirstOrDefault();
            if (occupancy == null)
                return BadRequest(new { message = "Койка не занята" });

            occupancy.DischargeDate = dto.DischargeDate ?? DateTime.UtcNow;
            occupancy.DischargeReason = dto.DischargeReason;
            bed.Status = Core.Enums.BedStatus.Available;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Пациент успешно выписан" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при выписке пациента", error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBed(Guid id)
    {
        try
        {
            var bed = await _context.Beds
                .Include(b => b.Ward)
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

            if (bed == null)
                return NotFound(new { message = "Койка не найдена" });

            var occupancy = await _context.BedOccupancies
                .Where(bo => bo.BedId == bed.Id && !bo.IsDeleted && bo.DischargeDate == null)
                .Include(bo => bo.Patient)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                id = bed.Id,
                bedNumber = bed.BedNumber,
                status = bed.Status.ToString(),
                notes = bed.Notes,
                wardId = bed.WardId,
                wardName = bed.Ward?.Name,
                currentOccupancy = occupancy != null ? new
                {
                    patientId = occupancy.PatientId,
                    patientName = occupancy.Patient != null ? $"{occupancy.Patient.LastName} {occupancy.Patient.FirstName}" : null,
                    admissionDate = occupancy.AdmissionDate,
                    plannedDischargeDate = occupancy.PlannedDischargeDate
                } : null
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении данных койки", error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateBed(Guid id, [FromBody] UpdateBedDto dto)
    {
        try
        {
            var bed = await _context.Beds
                .Include(b => b.Ward)
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

            if (bed == null)
                return NotFound(new { message = "Койка не найдена" });

            var hasOccupancy = await _context.BedOccupancies
                .AnyAsync(bo => bo.BedId == bed.Id && !bo.IsDeleted && bo.DischargeDate == null);

            Core.Enums.BedStatus? statusToSet = null;
            if (dto.Status.HasValue)
            {
                statusToSet = dto.Status.Value;
            }
            else if (!string.IsNullOrWhiteSpace(dto.StatusString))
            {
                if (Enum.TryParse<Core.Enums.BedStatus>(dto.StatusString, true, out var parsedStatus))
                {
                    statusToSet = parsedStatus;
                }
            }

            if (statusToSet.HasValue && statusToSet.Value == Core.Enums.BedStatus.Available && hasOccupancy)
            {
                statusToSet = null;
            }

            if (dto.BedNumber != null) bed.BedNumber = dto.BedNumber;
            if (statusToSet.HasValue) bed.Status = statusToSet.Value;
            if (dto.Notes != null) bed.Notes = dto.Notes;

            bed.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                id = bed.Id,
                bedNumber = bed.BedNumber,
                status = bed.Status.ToString(),
                notes = bed.Notes
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении койки", error = ex.Message });
        }
    }

    [HttpDelete("wards/{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteWard(Guid id)
    {
        try
        {
            var ward = await _context.Wards
                .Include(w => w.Beds.Where(b => !b.IsDeleted))
                    .ThenInclude(b => b.Occupancies.Where(bo => !bo.IsDeleted && bo.DischargeDate == null))
                .FirstOrDefaultAsync(w => w.Id == id && !w.IsDeleted);

            if (ward == null)
                return NotFound(new { message = "Палата не найдена" });

            // Проверка: нельзя удалить палату с занятыми койками
            var hasOccupiedBeds = ward.Beds.Any(b => 
                b.Occupancies.Any(bo => !bo.IsDeleted && bo.DischargeDate == null));

            if (hasOccupiedBeds)
                return BadRequest(new { message = "Невозможно удалить палату: есть занятые койки. Сначала выпишите всех пациентов." });

            // Мягкое удаление палаты и всех её коек
            ward.IsDeleted = true;
            ward.DeletedAt = DateTime.UtcNow;
            ward.UpdatedAt = DateTime.UtcNow;

            foreach (var bed in ward.Beds)
            {
                bed.IsDeleted = true;
                bed.DeletedAt = DateTime.UtcNow;
                bed.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Палата и все её койки удалены" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка удаления палаты");
            return StatusCode(500, new { message = "Ошибка удаления палаты", error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteBed(Guid id)
    {
        try
        {
            var bed = await _context.Beds
                .Include(b => b.Occupancies.Where(bo => !bo.IsDeleted && bo.DischargeDate == null))
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

            if (bed == null)
                return NotFound(new { message = "Койка не найдена" });

            // Проверка: нельзя удалить занятую койку
            if (bed.Occupancies.Any(bo => !bo.IsDeleted && bo.DischargeDate == null))
                return BadRequest(new { message = "Невозможно удалить койку: она занята пациентом" });

            // Мягкое удаление
            bed.IsDeleted = true;
            bed.DeletedAt = DateTime.UtcNow;
            bed.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Койка удалена" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка удаления койки");
            return StatusCode(500, new { message = "Ошибка удаления койки", error = ex.Message });
        }
    }

    /// <summary>
    /// Занять кровать (RESTful маршрут)
    /// </summary>
    [HttpPost("{id}/occupy")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> OccupyBedById(Guid id, [FromBody] OccupyBedByIdDto dto)
    {
        var bed = await _context.Beds
            .Include(b => b.Ward)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

        if (bed == null)
            return NotFound(new { message = "Кровать не найдена" });

        if (bed.Status != Core.Enums.BedStatus.Available)
            return BadRequest(new { message = "Кровать уже занята или недоступна" });

        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == dto.PatientId && !p.IsDeleted);

        if (patient == null)
            return NotFound(new { message = "Пациент не найден" });

        var occupancy = new Core.Entities.BedOccupancy
        {
            BedId = bed.Id,
            PatientId = dto.PatientId,
            AdmissionDate = dto.StartDate ?? DateTime.UtcNow,
            PlannedDischargeDate = dto.ExpectedEndDate,
            Notes = dto.Notes
        };

        _context.BedOccupancies.Add(occupancy);
        bed.Status = Core.Enums.BedStatus.Occupied;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Кровать занята", occupancy });
    }

    /// <summary>
    /// Освободить кровать (RESTful маршрут)
    /// </summary>
    [HttpPost("{id}/release")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> ReleaseBedById(Guid id, [FromBody] ReleaseBedByIdDto? dto = null)
    {
        var bed = await _context.Beds
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

        if (bed == null)
            return NotFound(new { message = "Кровать не найдена" });

        var occupancy = await _context.BedOccupancies
            .Where(bo => bo.BedId == id && bo.DischargeDate == null)
            .FirstOrDefaultAsync();

        if (occupancy == null)
            return BadRequest(new { message = "Кровать не занята" });

        occupancy.DischargeDate = dto?.EndDate ?? DateTime.UtcNow;
        occupancy.Notes = dto?.Notes;
        bed.Status = Core.Enums.BedStatus.Available;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Кровать освобождена", bed, occupancy });
    }
}

public class AdmitPatientDto
{
    [Required]
    public Guid PatientId { get; set; }
    public DateTime? AdmissionDate { get; set; }
    public DateTime? PlannedDischargeDate { get; set; }
    public string? AdmissionReason { get; set; }
}

public class DischargePatientDto
{
    public Guid? PatientId { get; set; }
    public DateTime? DischargeDate { get; set; }
    public string? DischargeReason { get; set; }
}

public class CreateBedDto
{
    public Guid WardId { get; set; }
    public string BedNumber { get; set; } = string.Empty;
    public Core.Enums.BedStatus? Status { get; set; }
    public string? StatusString { get; set; }
    public string? Notes { get; set; }
}

public class UpdateBedDto
{
    public string? BedNumber { get; set; }
    public Core.Enums.BedStatus? Status { get; set; }
    public string? StatusString { get; set; }
    public string? Notes { get; set; }
    public Guid? WardId { get; set; }
}

public class CreateWardDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public bool? IsActive { get; set; }
}

public class UpdateWardDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int? Capacity { get; set; }
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public bool? IsActive { get; set; }
}

public class OccupyBedByIdDto
{
    public Guid PatientId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }
    public string? Notes { get; set; }
}

public class ReleaseBedByIdDto
{
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}
