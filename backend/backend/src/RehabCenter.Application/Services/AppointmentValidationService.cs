using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для валидации конфликтов при создании/обновлении назначений
/// </summary>
public class AppointmentValidationService : IAppointmentValidationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<AppointmentValidationService> _logger;

    public AppointmentValidationService(
        RehabCenterDbContext context,
        ILogger<AppointmentValidationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Валидирует конфликты для нового назначения
    /// </summary>
    public async Task<AppointmentValidationResult> ValidateConcurrencyAsync(
        Guid? staffId,
        Guid? roomId,
        Guid? resourceId,
        DateTime scheduledDateTime,
        int durationMinutes,
        Guid? excludeAppointmentId = null)
    {
        var result = new AppointmentValidationResult
        {
            IsValid = true
        };

        var endDateTime = scheduledDateTime.AddMinutes(durationMinutes);

        // Валидация базовых параметров
        if (durationMinutes <= 0)
        {
            result.IsValid = false;
            result.ErrorMessage = "Длительность назначения должна быть больше 0";
            return result;
        }

        if (scheduledDateTime < DateTime.UtcNow.AddMinutes(-5)) // Разрешаем небольшую погрешность
        {
            result.IsValid = false;
            result.ErrorMessage = "Нельзя создавать назначения в прошлом";
            return result;
        }

        // Проверка конфликтов с сотрудником
        if (staffId.HasValue)
        {
            result.StaffConflicts = await CheckStaffConflictsAsync(
                staffId.Value,
                scheduledDateTime,
                endDateTime,
                excludeAppointmentId);
        }

        // Проверка конфликтов с кабинетом
        if (roomId.HasValue)
        {
            result.RoomConflicts = await CheckRoomConflictsAsync(
                roomId.Value,
                scheduledDateTime,
                endDateTime,
                excludeAppointmentId);
        }

        // Проверка конфликтов с ресурсом
        if (resourceId.HasValue)
        {
            result.ResourceConflicts = await CheckResourceConflictsAsync(
                new[] { resourceId.Value },
                scheduledDateTime,
                endDateTime,
                excludeAppointmentId);
        }

        // Определяем общий результат
        if (result.StaffConflicts.Any() || result.RoomConflicts.Any() || result.ResourceConflicts.Any())
        {
            result.IsValid = false;
            result.ErrorMessage = BuildErrorMessage(result);
        }

        return result;
    }

    /// <summary>
    /// Валидирует конфликты для множественных ресурсов
    /// </summary>
    public async Task<AppointmentValidationResult> ValidateMultipleResourcesAsync(
        Guid? staffId,
        Guid? roomId,
        IEnumerable<Guid> resourceIds,
        DateTime scheduledDateTime,
        int durationMinutes,
        Guid? excludeAppointmentId = null)
    {
        var result = new AppointmentValidationResult
        {
            IsValid = true
        };

        var endDateTime = scheduledDateTime.AddMinutes(durationMinutes);
        var resourceIdsList = resourceIds.ToList();

        // Валидация базовых параметров
        if (durationMinutes <= 0)
        {
            result.IsValid = false;
            result.ErrorMessage = "Длительность назначения должна быть больше 0";
            return result;
        }

        if (scheduledDateTime < DateTime.UtcNow.AddMinutes(-5))
        {
            result.IsValid = false;
            result.ErrorMessage = "Нельзя создавать назначения в прошлом";
            return result;
        }

        // Проверка конфликтов с сотрудником
        if (staffId.HasValue)
        {
            result.StaffConflicts = await CheckStaffConflictsAsync(
                staffId.Value,
                scheduledDateTime,
                endDateTime,
                excludeAppointmentId);
        }

        // Проверка конфликтов с кабинетом
        if (roomId.HasValue)
        {
            result.RoomConflicts = await CheckRoomConflictsAsync(
                roomId.Value,
                scheduledDateTime,
                endDateTime,
                excludeAppointmentId);
        }

        // Проверка конфликтов с ресурсами
        if (resourceIdsList.Any())
        {
            result.ResourceConflicts = await CheckResourceConflictsAsync(
                resourceIdsList,
                scheduledDateTime,
                endDateTime,
                excludeAppointmentId);
        }

        // Определяем общий результат
        if (result.StaffConflicts.Any() || result.RoomConflicts.Any() || result.ResourceConflicts.Any())
        {
            result.IsValid = false;
            result.ErrorMessage = BuildErrorMessage(result);
        }

        return result;
    }

    /// <summary>
    /// Проверяет конфликты с сотрудником
    /// </summary>
    private async Task<List<ConflictInfo>> CheckStaffConflictsAsync(
        Guid staffId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeAppointmentId)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted &&
                       a.Status != AppointmentStatus.Cancelled &&
                       a.StaffId == staffId &&
                       // Проверка пересечения интервалов времени
                       a.ScheduledDateTime < endTime &&
                       a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > startTime);

        if (excludeAppointmentId.HasValue)
        {
            query = query.Where(a => a.Id != excludeAppointmentId.Value);
        }

        var conflicts = await query
            .Select(a => new ConflictInfo
            {
                AppointmentId = a.Id,
                StartTime = a.ScheduledDateTime,
                EndTime = a.ScheduledDateTime.AddMinutes(a.DurationMinutes),
                PatientId = a.PatientId,
                PatientName = a.Patient != null
                    ? $"{a.Patient.LastName} {a.Patient.FirstName} {a.Patient.MiddleName ?? ""}".Trim()
                    : null,
                Status = a.Status.ToString()
            })
            .ToListAsync();

        return conflicts;
    }

    /// <summary>
    /// Проверяет конфликты с кабинетом
    /// </summary>
    private async Task<List<ConflictInfo>> CheckRoomConflictsAsync(
        Guid roomId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeAppointmentId)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted &&
                       a.Status != AppointmentStatus.Cancelled &&
                       a.RoomId == roomId &&
                       // Проверка пересечения интервалов времени
                       a.ScheduledDateTime < endTime &&
                       a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > startTime);

        if (excludeAppointmentId.HasValue)
        {
            query = query.Where(a => a.Id != excludeAppointmentId.Value);
        }

        var conflicts = await query
            .Select(a => new ConflictInfo
            {
                AppointmentId = a.Id,
                StartTime = a.ScheduledDateTime,
                EndTime = a.ScheduledDateTime.AddMinutes(a.DurationMinutes),
                PatientId = a.PatientId,
                PatientName = a.Patient != null
                    ? $"{a.Patient.LastName} {a.Patient.FirstName} {a.Patient.MiddleName ?? ""}".Trim()
                    : null,
                Status = a.Status.ToString()
            })
            .ToListAsync();

        return conflicts;
    }

    /// <summary>
    /// Проверяет конфликты с ресурсами
    /// </summary>
    private async Task<List<ResourceConflictInfo>> CheckResourceConflictsAsync(
        IEnumerable<Guid> resourceIds,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeAppointmentId)
    {
        var resourceIdsList = resourceIds.ToList();
        if (!resourceIdsList.Any())
            return new List<ResourceConflictInfo>();

        // Проверяем конфликты через AppointmentResources
        var query = _context.AppointmentResources
            .AsNoTracking()
            .Where(ar => !ar.IsDeleted &&
                        resourceIdsList.Contains(ar.ResourceId) &&
                        // Проверка пересечения интервалов времени
                        (ar.StartTime ?? ar.Appointment.ScheduledDateTime) < endTime &&
                        (ar.EndTime ?? ar.Appointment.ScheduledDateTime.AddMinutes(ar.Appointment.DurationMinutes)) > startTime)
            .Where(ar => !ar.Appointment.IsDeleted &&
                        ar.Appointment.Status != AppointmentStatus.Cancelled);

        if (excludeAppointmentId.HasValue)
        {
            query = query.Where(ar => ar.AppointmentId != excludeAppointmentId.Value);
        }

        var conflicts = await query
            .Select(ar => new ResourceConflictInfo
            {
                AppointmentId = ar.AppointmentId,
                ResourceId = ar.ResourceId,
                ResourceName = ar.Resource.Name,
                StartTime = ar.StartTime ?? ar.Appointment.ScheduledDateTime,
                EndTime = ar.EndTime ?? ar.Appointment.ScheduledDateTime.AddMinutes(ar.Appointment.DurationMinutes),
                PatientId = ar.Appointment.PatientId,
                PatientName = ar.Appointment.Patient != null
                    ? $"{ar.Appointment.Patient.LastName} {ar.Appointment.Patient.FirstName} {ar.Appointment.Patient.MiddleName ?? ""}".Trim()
                    : null,
                Status = ar.Appointment.Status.ToString()
            })
            .Distinct()
            .ToListAsync();

        return conflicts;
    }

    /// <summary>
    /// Формирует сообщение об ошибке на основе конфликтов
    /// </summary>
    private string BuildErrorMessage(AppointmentValidationResult result)
    {
        var messages = new List<string>();

        if (result.StaffConflicts.Any())
        {
            messages.Add($"Сотрудник занят ({result.StaffConflicts.Count} конфликт(ов))");
        }

        if (result.RoomConflicts.Any())
        {
            messages.Add($"Кабинет занят ({result.RoomConflicts.Count} конфликт(ов))");
        }

        if (result.ResourceConflicts.Any())
        {
            var resourceNames = result.ResourceConflicts
                .Select(c => c.ResourceName)
                .Distinct()
                .ToList();
            messages.Add($"Ресурсы заняты: {string.Join(", ", resourceNames)} ({result.ResourceConflicts.Count} конфликт(ов))");
        }

        return string.Join("; ", messages);
    }
}







