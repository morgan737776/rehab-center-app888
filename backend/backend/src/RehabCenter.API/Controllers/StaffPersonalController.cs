using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Личный кабинет сотрудника
/// </summary>
[ApiController]
[Route("api/staff/personal")]
[Authorize(Policy = "StaffOnly")]
public class StaffPersonalController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<StaffPersonalController> _logger;

    public StaffPersonalController(
        RehabCenterDbContext context,
        ILogger<StaffPersonalController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить ID текущего сотрудника
    /// </summary>
    private async Task<Guid?> GetCurrentStaffIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out var userGuid))
            return null;

        var staff = await _context.Staff
            .Where(s => s.UserId == userGuid && !s.IsDeleted && s.IsActive)
            .FirstOrDefaultAsync();

        return staff?.Id;
    }

    /// <summary>
    /// Получить профиль текущего сотрудника
    /// </summary>
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var staffEntity = await _context.Staff
            .Include(s => s.User)
            .Where(s => s.Id == staffId.Value && !s.IsDeleted)
            .FirstOrDefaultAsync();

        if (staffEntity == null)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var staff = new
        {
            staffEntity.Id,
            staffEntity.FirstName,
            staffEntity.LastName,
            staffEntity.MiddleName,
            FullName = $"{staffEntity.LastName} {staffEntity.FirstName} {staffEntity.MiddleName ?? ""}".Trim(),
            staffEntity.DateOfBirth,
            staffEntity.Gender,
            staffEntity.Phone,
            staffEntity.Email,
            staffEntity.Position,
            staffEntity.Specialization,
            staffEntity.HireDate,
            staffEntity.IsActive,
            UserId = staffEntity.UserId,
            UserName = staffEntity.User?.UserName
        };

        return Ok(staff);
    }

    /// <summary>
    /// Получить расписание текущего сотрудника
    /// </summary>
    [HttpGet("schedule")]
    public async Task<IActionResult> GetMySchedule(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? view) // day, week, month
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        // Определяем диапазон дат по умолчанию
        var start = startDate ?? DateTime.UtcNow.Date;
        var end = endDate ?? DateTime.UtcNow.Date.AddDays(1);

        // Корректируем диапазон в зависимости от вида
        if (!string.IsNullOrEmpty(view))
        {
            switch (view.ToLower())
            {
                case "day":
                    end = start.AddDays(1);
                    break;
                case "week":
                    end = start.AddDays(7);
                    break;
                case "month":
                    end = start.AddMonths(1);
                    break;
            }
        }

        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Include(a => a.Room)
            .Include(a => a.Resource)
            .Where(a => !a.IsDeleted &&
                       a.StaffId == staffId.Value &&
                       a.ScheduledDateTime >= start &&
                       a.ScheduledDateTime < end)
            .OrderBy(a => a.ScheduledDateTime)
            .ToListAsync();

        // Получаем количество заключений отдельным запросом
        var appointmentIds = appointments.Select(a => a.Id).ToList();
        var conclusionsCounts = await _context.ProcedureConclusions
            .Where(c => appointmentIds.Contains(c.AppointmentId) && !c.IsDeleted)
            .GroupBy(c => c.AppointmentId)
            .Select(g => new { AppointmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AppointmentId, x => x.Count);

        var result = appointments.Select(a => new
        {
            a.Id,
            a.PatientId,
            PatientName = a.Patient != null ? $"{a.Patient.LastName} {a.Patient.FirstName} {a.Patient.MiddleName ?? ""}".Trim() : "Не указан",
            PatientPhone = a.Patient?.Phone ?? "",
            a.ServiceId,
            ServiceName = a.Service?.Name ?? "Не указана",
            ServiceDuration = a.Service?.DurationMinutes ?? 0,
            a.ScheduledDateTime,
            a.DurationMinutes,
            a.Status,
            StatusName = a.Status.ToString(),
            a.FormType,
            FormTypeName = a.FormType.ToString(),
            a.RoomId,
            RoomName = a.Room?.Name,
            a.ResourceId,
            ResourceName = a.Resource?.Name,
            a.Notes,
            a.ActualStartTime,
            a.ActualEndTime,
            HasConclusion = conclusionsCounts.ContainsKey(a.Id),
            ConclusionCount = conclusionsCounts.GetValueOrDefault(a.Id, 0),
            IsOverdue = a.Status == AppointmentStatus.Scheduled && a.ScheduledDateTime < DateTime.UtcNow,
            CanComplete = a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.InProgress,
            CanAddConclusion = a.Status != AppointmentStatus.Cancelled // Можно добавлять заключение для всех статусов кроме отмененных
        }).ToList();

        return Ok(new
        {
            StartDate = start,
            EndDate = end,
            View = view ?? "day",
            TotalCount = result.Count,
            Appointments = result,
            Statistics = new
            {
                Total = result.Count,
                Scheduled = result.Count(a => a.Status == AppointmentStatus.Scheduled),
                InProgress = result.Count(a => a.Status == AppointmentStatus.InProgress),
                Completed = result.Count(a => a.Status == AppointmentStatus.Completed),
                Cancelled = result.Count(a => a.Status == AppointmentStatus.Cancelled),
                NoShow = result.Count(a => a.Status == AppointmentStatus.NoShow),
                WithConclusions = result.Count(a => a.HasConclusion),
                Overdue = result.Count(a => a.IsOverdue)
            }
        });
    }

    /// <summary>
    /// Обновить статус назначения
    /// </summary>
    [HttpPut("appointments/{id}/status")]
    public async Task<IActionResult> UpdateAppointmentStatus(
        Guid id,
        [FromBody] UpdateAppointmentStatusRequest request)
    {
        if (request == null)
        {
            return BadRequest(new { message = "Тело запроса не может быть пустым" });
        }

        // Проверяем, что статус валиден
        if (!Enum.IsDefined(typeof(AppointmentStatus), request.Status))
        {
            return BadRequest(new { 
                message = "Некорректный статус назначения",
                validStatuses = Enum.GetNames(typeof(AppointmentStatus))
            });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(new { 
                message = "Некорректные данные запроса",
                errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
            });
        }

        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var appointment = await _context.Appointments
            .Where(a => a.Id == id && a.StaffId == staffId.Value && !a.IsDeleted)
            .FirstOrDefaultAsync();

        if (appointment == null)
            return NotFound(new { message = "Назначение не найдено" });

        // Обновляем статус
        appointment.Status = request.Status;
        appointment.UpdatedAt = DateTime.UtcNow;

        if (request.Status == AppointmentStatus.InProgress && !appointment.ActualStartTime.HasValue)
        {
            appointment.ActualStartTime = DateTime.UtcNow;
        }

        if (request.Status == AppointmentStatus.Completed && !appointment.ActualEndTime.HasValue)
        {
            appointment.ActualEndTime = DateTime.UtcNow;
        }

        if (request.Status == AppointmentStatus.Cancelled && !string.IsNullOrEmpty(request.CancellationReason))
        {
            appointment.CancellationReason = request.CancellationReason;
        }

        if (!string.IsNullOrEmpty(request.Notes))
        {
            appointment.Notes = request.Notes;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Staff {StaffId} updated appointment {AppointmentId} status to {Status}",
            staffId.Value, id, request.Status);

        return Ok(new
        {
            message = "Статус назначения обновлен",
            appointment = new
            {
                appointment.Id,
                appointment.Status,
                appointment.ActualStartTime,
                appointment.ActualEndTime
            }
        });
    }

    /// <summary>
    /// Добавить заключение к процедуре
    /// </summary>
    [HttpPost("appointments/{id}/conclusion")]
    public async Task<IActionResult> AddConclusion(
        Guid id,
        [FromBody] CreateConclusionRequest request)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .Where(a => a.Id == id && a.StaffId == staffId.Value && !a.IsDeleted)
            .FirstOrDefaultAsync();

        if (appointment == null)
            return NotFound(new { message = "Назначение не найдено" });

        // Создаем заключение
        var conclusion = new ProcedureConclusion
        {
            Id = Guid.NewGuid(),
            AppointmentId = id,
            StaffId = staffId.Value,
            PatientId = appointment.PatientId,
            ConclusionType = request.ConclusionType,
            ConclusionText = request.ConclusionText,
            PatientComplaints = request.PatientComplaints,
            ObjectiveData = request.ObjectiveData,
            Recommendations = request.Recommendations,
            AdditionalDataJson = request.AdditionalDataJson,
            ConclusionDateTime = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _context.ProcedureConclusions.Add(conclusion);

        // Если процедура еще не завершена, можем автоматически завершить
        if (request.AutoComplete && appointment.Status != AppointmentStatus.Completed)
        {
            appointment.Status = AppointmentStatus.Completed;
            appointment.ActualEndTime = DateTime.UtcNow;
            appointment.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Staff {StaffId} added conclusion to appointment {AppointmentId}",
            staffId.Value, id);

        return Ok(new
        {
            message = "Заключение добавлено",
            conclusionId = conclusion.Id,
            conclusion = new
            {
                conclusion.Id,
                conclusion.ConclusionType,
                conclusion.ConclusionText,
                conclusion.ConclusionDateTime
            }
        });
    }

    /// <summary>
    /// Прикрепить файл к заключению
    /// </summary>
    [HttpPost("conclusions/{conclusionId}/attachments")]
    public async Task<IActionResult> AttachFileToConclusion(
        Guid conclusionId,
        [FromForm] IFormFile file,
        [FromForm] string? description = null)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var conclusion = await _context.ProcedureConclusions
            .Where(c => c.Id == conclusionId && c.StaffId == staffId.Value && !c.IsDeleted)
            .FirstOrDefaultAsync();

        if (conclusion == null)
            return NotFound(new { message = "Заключение не найдено" });

        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Файл не предоставлен" });

        if (file.Length > 50 * 1024 * 1024) // 50MB limit
            return BadRequest(new { message = "Размер файла превышает 50 МБ" });

        try
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "uploads", "documents");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileExtension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var document = new Document
            {
                Id = Guid.NewGuid(),
                FileName = fileName,
                OriginalFileName = file.FileName,
                FilePath = filePath,
                MimeType = file.ContentType,
                FileSizeBytes = file.Length,
                Category = "Заключение",
                Description = description,
                PatientId = conclusion.PatientId,
                StaffId = staffId.Value,
                ProcedureConclusionId = conclusionId,
                UploadedByUserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Staff {StaffId} attached file {FileName} to conclusion {ConclusionId}",
                staffId.Value, file.FileName, conclusionId);

            return Ok(new
            {
                message = "Файл прикреплен",
                document = new
                {
                    document.Id,
                    document.OriginalFileName,
                    document.FileSizeBytes,
                    document.MimeType
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при прикреплении файла к заключению");
            return StatusCode(500, new { message = "Ошибка при прикреплении файла" });
        }
    }

    /// <summary>
    /// Получить прикрепленные файлы к заключению
    /// </summary>
    [HttpGet("conclusions/{conclusionId}/attachments")]
    public async Task<IActionResult> GetConclusionAttachments(Guid conclusionId)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var conclusion = await _context.ProcedureConclusions
            .Where(c => c.Id == conclusionId && c.StaffId == staffId.Value && !c.IsDeleted)
            .FirstOrDefaultAsync();

        if (conclusion == null)
            return NotFound(new { message = "Заключение не найдено" });

        var documents = await _context.Documents
            .Where(d => d.ProcedureConclusionId == conclusionId && !d.IsDeleted)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new
            {
                d.Id,
                d.OriginalFileName,
                d.FileName,
                d.FileSizeBytes,
                d.MimeType,
                d.Description,
                d.CreatedAt,
                FileSizeMB = Math.Round(d.FileSizeBytes / 1024.0 / 1024.0, 2)
            })
            .ToListAsync();

        return Ok(documents);
    }

    /// <summary>
    /// Удалить прикрепленный файл
    /// </summary>
    [HttpDelete("conclusions/{conclusionId}/attachments/{documentId}")]
    public async Task<IActionResult> DeleteConclusionAttachment(Guid conclusionId, Guid documentId)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var conclusion = await _context.ProcedureConclusions
            .Where(c => c.Id == conclusionId && c.StaffId == staffId.Value && !c.IsDeleted)
            .FirstOrDefaultAsync();

        if (conclusion == null)
            return NotFound(new { message = "Заключение не найдено" });

        var document = await _context.Documents
            .Where(d => d.Id == documentId && d.ProcedureConclusionId == conclusionId && !d.IsDeleted)
            .FirstOrDefaultAsync();

        if (document == null)
            return NotFound(new { message = "Файл не найден" });

        document.IsDeleted = true;
        document.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Staff {StaffId} deleted attachment {DocumentId} from conclusion {ConclusionId}",
            staffId.Value, documentId, conclusionId);

        return Ok(new { message = "Файл удален" });
    }

    /// <summary>
    /// Получить заключения по процедуре
    /// </summary>
    [HttpGet("appointments/{id}/conclusions")]
    public async Task<IActionResult> GetConclusions(Guid id)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var appointment = await _context.Appointments
            .Where(a => a.Id == id && a.StaffId == staffId.Value && !a.IsDeleted)
            .FirstOrDefaultAsync();

        if (appointment == null)
            return NotFound(new { message = "Назначение не найдено" });

        var conclusions = await _context.ProcedureConclusions
            .Include(c => c.Staff)
            .Where(c => c.AppointmentId == id && !c.IsDeleted)
            .OrderByDescending(c => c.ConclusionDateTime)
            .Select(c => new
            {
                c.Id,
                c.ConclusionType,
                c.ConclusionText,
                c.PatientComplaints,
                c.ObjectiveData,
                c.Recommendations,
                c.ConclusionDateTime,
                StaffName = $"{c.Staff.LastName} {c.Staff.FirstName} {c.Staff.MiddleName ?? ""}".Trim(),
                StaffPosition = c.Staff.Position,
                c.CreatedAt
            })
            .ToListAsync();

        return Ok(conclusions);
    }

    /// <summary>
    /// Обновить заключение
    /// </summary>
    [HttpPut("conclusions/{id}")]
    public async Task<IActionResult> UpdateConclusion(
        Guid id,
        [FromBody] UpdateConclusionRequest request)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var conclusion = await _context.ProcedureConclusions
            .Where(c => c.Id == id && c.StaffId == staffId.Value && !c.IsDeleted)
            .FirstOrDefaultAsync();

        if (conclusion == null)
            return NotFound(new { message = "Заключение не найдено" });

        // Обновляем поля
        if (!string.IsNullOrEmpty(request.ConclusionText))
            conclusion.ConclusionText = request.ConclusionText;

        if (request.PatientComplaints != null)
            conclusion.PatientComplaints = request.PatientComplaints;

        if (request.ObjectiveData != null)
            conclusion.ObjectiveData = request.ObjectiveData;

        if (request.Recommendations != null)
            conclusion.Recommendations = request.Recommendations;

        if (request.AdditionalDataJson != null)
            conclusion.AdditionalDataJson = request.AdditionalDataJson;

        conclusion.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Staff {StaffId} updated conclusion {ConclusionId}",
            staffId.Value, id);

        return Ok(new { message = "Заключение обновлено" });
    }

    /// <summary>
    /// Удалить заключение
    /// </summary>
    [HttpDelete("conclusions/{id}")]
    public async Task<IActionResult> DeleteConclusion(Guid id)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var conclusion = await _context.ProcedureConclusions
            .Where(c => c.Id == id && c.StaffId == staffId.Value && !c.IsDeleted)
            .FirstOrDefaultAsync();

        if (conclusion == null)
            return NotFound(new { message = "Заключение не найдено" });

        conclusion.IsDeleted = true;
        conclusion.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Staff {StaffId} deleted conclusion {ConclusionId}",
            staffId.Value, id);

        return Ok(new { message = "Заключение удалено" });
    }

    /// <summary>
    /// Получить статистику работы за период
    /// </summary>
    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var start = startDate ?? DateTime.UtcNow.Date.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow.Date.AddDays(1);

        var appointments = await _context.Appointments
            .Where(a => !a.IsDeleted &&
                       a.StaffId == staffId.Value &&
                       a.ScheduledDateTime >= start &&
                       a.ScheduledDateTime < end)
            .ToListAsync();

        var conclusions = await _context.ProcedureConclusions
            .Where(c => !c.IsDeleted &&
                       c.StaffId == staffId.Value &&
                       c.ConclusionDateTime >= start &&
                       c.ConclusionDateTime < end)
            .ToListAsync();

        return Ok(new
        {
            Period = new { Start = start, End = end },
            Appointments = new
            {
                Total = appointments.Count,
                Completed = appointments.Count(a => a.Status == AppointmentStatus.Completed),
                Cancelled = appointments.Count(a => a.Status == AppointmentStatus.Cancelled),
                NoShow = appointments.Count(a => a.Status == AppointmentStatus.NoShow),
                TotalHours = appointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .Sum(a => a.DurationMinutes) / 60.0,
                CompletionRate = appointments.Count > 0
                    ? (double)appointments.Count(a => a.Status == AppointmentStatus.Completed) / appointments.Count * 100
                    : 0
            },
            Conclusions = new
            {
                Total = conclusions.Count,
                ByType = conclusions
                    .GroupBy(c => c.ConclusionType)
                    .Select(g => new { Type = g.Key, Count = g.Count() })
                    .ToList()
            }
        });
    }

    /// <summary>
    /// Получить график загрузки сотрудника
    /// </summary>
    [HttpGet("workload")]
    public async Task<IActionResult> GetWorkload(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var start = startDate ?? DateTime.UtcNow.Date;
        var end = endDate ?? DateTime.UtcNow.Date.AddDays(7);

        var appointments = await _context.Appointments
            .Where(a => !a.IsDeleted &&
                       a.StaffId == staffId.Value &&
                       a.ScheduledDateTime >= start &&
                       a.ScheduledDateTime < end)
            .ToListAsync();

        // Группировка по дням
        var dailyWorkload = appointments
            .GroupBy(a => a.ScheduledDateTime.Date)
            .Select(g => new
            {
                Date = g.Key,
                TotalAppointments = g.Count(),
                Completed = g.Count(a => a.Status == AppointmentStatus.Completed),
                Pending = g.Count(a => a.Status == AppointmentStatus.Scheduled),
                NoShow = g.Count(a => a.Status == AppointmentStatus.NoShow),
                TotalMinutes = g.Sum(a => a.DurationMinutes),
                TotalHours = Math.Round(g.Sum(a => a.DurationMinutes) / 60.0, 2)
            })
            .OrderBy(x => x.Date)
            .ToList();

        // Распределение по часам
        var hourlyDistribution = appointments
            .GroupBy(a => a.ScheduledDateTime.Hour)
            .Select(g => new
            {
                Hour = g.Key,
                Count = g.Count(),
                AverageMinutes = Math.Round(g.Average(a => a.DurationMinutes), 2)
            })
            .OrderBy(x => x.Hour)
            .ToList();

        return Ok(new
        {
            Period = new { Start = start, End = end },
            DailyWorkload = dailyWorkload,
            HourlyDistribution = hourlyDistribution,
            Summary = new
            {
                TotalAppointments = appointments.Count,
                TotalHours = Math.Round(appointments.Sum(a => a.DurationMinutes) / 60.0, 2),
                AveragePerDay = dailyWorkload.Any() ? Math.Round((double)appointments.Count / dailyWorkload.Count, 2) : 0
            }
        });
    }

    /// <summary>
    /// Получить историю заключений сотрудника с пагинацией
    /// </summary>
    [HttpGet("conclusions/history")]
    public async Task<IActionResult> GetConclusionsHistory(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var start = startDate ?? DateTime.UtcNow.Date.AddMonths(-3);
        var end = endDate ?? DateTime.UtcNow.Date.AddDays(1);

        var query = _context.ProcedureConclusions
            .Include(c => c.Patient)
            .Include(c => c.Appointment)
                .ThenInclude(a => a.Service)
            .Where(c => !c.IsDeleted &&
                       c.StaffId == staffId.Value &&
                       c.ConclusionDateTime >= start &&
                       c.ConclusionDateTime < end)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(c =>
                c.ConclusionText.Contains(searchTerm) ||
                c.Patient.FirstName.Contains(searchTerm) ||
                c.Patient.LastName.Contains(searchTerm) ||
                c.ConclusionType.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync();
        var conclusions = await query
            .OrderByDescending(c => c.ConclusionDateTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.ConclusionDateTime,
                c.ConclusionType,
                ConclusionPreview = c.ConclusionText.Length > 200
                    ? c.ConclusionText.Substring(0, 200) + "..."
                    : c.ConclusionText,
                Patient = new
                {
                    c.Patient.Id,
                    FullName = $"{c.Patient.LastName} {c.Patient.FirstName} {c.Patient.MiddleName ?? ""}".Trim(),
                    c.Patient.DateOfBirth
                },
                Appointment = c.Appointment != null ? new
                {
                    c.Appointment.Id,
                    c.Appointment.ScheduledDateTime,
                    ServiceName = c.Appointment.Service != null ? c.Appointment.Service.Name : "Не указано"
                } : null
            })
            .ToListAsync();

        return Ok(new
        {
            Conclusions = conclusions,
            Pagination = new
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            }
        });
    }

    /// <summary>
    /// Экспорт расписания в CSV
    /// </summary>
    [HttpGet("schedule/export")]
    public async Task<IActionResult> ExportSchedule(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var staff = await _context.Staff
            .Where(s => s.Id == staffId.Value && !s.IsDeleted)
            .FirstOrDefaultAsync();

        if (staff == null)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var start = startDate ?? DateTime.UtcNow.Date;
        var end = endDate ?? DateTime.UtcNow.Date.AddDays(30);

        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Include(a => a.Resource)
            .Include(a => a.Room)
            .Where(a => !a.IsDeleted &&
                       a.StaffId == staffId.Value &&
                       a.ScheduledDateTime >= start &&
                       a.ScheduledDateTime < end)
            .OrderBy(a => a.ScheduledDateTime)
            .ToListAsync();

        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Дата,Время начала,Время окончания,Длительность (мин),Пациент,Телефон,Услуга,Кабинет,Статус,Примечания");

        foreach (var apt in appointments)
        {
            var patientName = apt.Patient != null
                ? $"{apt.Patient.LastName} {apt.Patient.FirstName} {apt.Patient.MiddleName ?? ""}".Trim()
                : "Не указан";
            var patientPhone = apt.Patient?.Phone ?? "";
            var serviceName = apt.Service?.Name ?? "Не указана";
            var roomName = apt.Room?.Name ?? "";
            var status = apt.Status.ToString();
            var notes = apt.Notes?.Replace("\"", "\"\"") ?? "";
            var endTime = apt.ScheduledDateTime.AddMinutes(apt.DurationMinutes);

            csv.AppendLine($"\"{apt.ScheduledDateTime:dd.MM.yyyy}\",\"{apt.ScheduledDateTime:HH:mm}\",\"{endTime:HH:mm}\",\"{apt.DurationMinutes}\",\"{patientName}\",\"{patientPhone}\",\"{serviceName}\",\"{roomName}\",\"{status}\",\"{notes}\"");
        }

        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        var fileName = $"schedule_{staff.LastName}_{start:yyyyMMdd}_{end:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    /// <summary>
    /// Получить предстоящие процедуры (ближайшие 24 часа)
    /// </summary>
    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming()
    {
        var staffId = await GetCurrentStaffIdAsync();
        if (!staffId.HasValue)
            return NotFound(new { message = "Профиль сотрудника не найден" });

        var now = DateTime.UtcNow;
        var next24Hours = now.AddHours(24);

        var upcoming = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Include(a => a.Room)
            .Where(a => !a.IsDeleted &&
                       a.StaffId == staffId.Value &&
                       a.ScheduledDateTime >= now &&
                       a.ScheduledDateTime <= next24Hours &&
                       a.Status == AppointmentStatus.Scheduled)
            .OrderBy(a => a.ScheduledDateTime)
            .Select(a => new
            {
                a.Id,
                a.ScheduledDateTime,
                MinutesUntilStart = (int)(a.ScheduledDateTime - now).TotalMinutes,
                Patient = new
                {
                    a.Patient.Id,
                    FullName = $"{a.Patient.LastName} {a.Patient.FirstName} {a.Patient.MiddleName ?? ""}".Trim(),
                    a.Patient.Phone
                },
                Service = new
                {
                    a.Service.Name,
                    a.Service.DurationMinutes
                },
                Room = a.Room != null ? new { a.Room.Name, a.Room.Floor } : null,
                a.Notes
            })
            .ToListAsync();

        return Ok(new
        {
            CurrentTime = now,
            UpcomingAppointments = upcoming,
            Count = upcoming.Count,
            NextAppointment = upcoming.FirstOrDefault()
        });
    }
}

// DTO классы для запросов
public class UpdateAppointmentStatusRequest
{
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public AppointmentStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
}

public class CreateConclusionRequest
{
    public string ConclusionType { get; set; } = string.Empty;
    public string ConclusionText { get; set; } = string.Empty;
    public string? PatientComplaints { get; set; }
    public string? ObjectiveData { get; set; }
    public string? Recommendations { get; set; }
    public string? AdditionalDataJson { get; set; }
    public bool AutoComplete { get; set; } = false;
}

public class UpdateConclusionRequest
{
    public string? ConclusionText { get; set; }
    public string? PatientComplaints { get; set; }
    public string? ObjectiveData { get; set; }
    public string? Recommendations { get; set; }
    public string? AdditionalDataJson { get; set; }
}


