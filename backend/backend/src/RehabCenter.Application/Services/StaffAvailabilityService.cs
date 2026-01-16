using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

// Внутренние классы для работы с графиком

/// <summary>
/// Сервис для проверки доступности сотрудника с учетом графика работы и отпусков
/// </summary>
public class StaffAvailabilityService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<StaffAvailabilityService> _logger;

    public StaffAvailabilityService(
        RehabCenterDbContext context,
        ILogger<StaffAvailabilityService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Проверяет доступность сотрудника в указанное время
    /// </summary>
    public async Task<StaffAvailabilityResult> CheckAvailabilityAsync(
        Guid staffId,
        DateTime scheduledDateTime,
        int durationMinutes)
    {
        var endDateTime = scheduledDateTime.AddMinutes(durationMinutes);
        var date = scheduledDateTime.Date;
        var timeOfDay = scheduledDateTime.TimeOfDay;

        // Получаем данные сотрудника
        var staff = await _context.Staff
            .Include(s => s.Absences)
            .FirstOrDefaultAsync(s => s.Id == staffId && !s.IsDeleted);

        if (staff == null)
        {
            return new StaffAvailabilityResult
            {
                IsAvailable = false,
                Reason = "Сотрудник не найден"
            };
        }

        if (!staff.IsActive)
        {
            return new StaffAvailabilityResult
            {
                IsAvailable = false,
                Reason = "Сотрудник неактивен"
            };
        }

        // Проверяем отпуска и больничные
        var activeAbsence = staff.Absences
            .Where(a => !a.IsDeleted && a.IsApproved)
            .FirstOrDefault(a => 
                scheduledDateTime >= a.StartDate.Date && 
                scheduledDateTime <= a.EndDate.Date.AddDays(1).AddTicks(-1));

        if (activeAbsence != null)
        {
            return new StaffAvailabilityResult
            {
                IsAvailable = false,
                Reason = $"Сотрудник в отпуске/больничном ({activeAbsence.AbsenceType}) с {activeAbsence.StartDate:dd.MM.yyyy} по {activeAbsence.EndDate:dd.MM.yyyy}",
                AbsenceType = activeAbsence.AbsenceType
            };
        }

        // Проверяем график работы
        if (!string.IsNullOrEmpty(staff.WorkScheduleJson))
        {
            var isInWorkSchedule = IsTimeInWorkSchedule(staff.WorkScheduleJson, date, timeOfDay, durationMinutes);
            if (!isInWorkSchedule)
            {
                return new StaffAvailabilityResult
                {
                    IsAvailable = false,
                    Reason = "Время вне графика работы сотрудника"
                };
            }
        }

        return new StaffAvailabilityResult
        {
            IsAvailable = true
        };
    }

    /// <summary>
    /// Проверяет, находится ли время в графике работы
    /// </summary>
    private bool IsTimeInWorkSchedule(string workScheduleJson, DateTime date, TimeSpan timeOfDay, int durationMinutes)
    {
        try
        {
            var schedule = JsonSerializer.Deserialize<WorkSchedule>(workScheduleJson);
            if (schedule == null || schedule.Days == null || schedule.Days.Count == 0)
                return true; // Если график не настроен, считаем что доступен всегда

            var dayOfWeek = (int)date.DayOfWeek; // 0 = Sunday, 6 = Saturday
            // Конвертируем в формат: 0 = Monday, 6 = Sunday
            var dayIndex = dayOfWeek == 0 ? 6 : dayOfWeek - 1;

            var daySchedule = schedule.Days.FirstOrDefault(d => d.DayOfWeek == dayIndex);
            if (daySchedule == null || !daySchedule.IsWorking)
                return false; // Выходной день

            if (daySchedule.TimeSlots == null || daySchedule.TimeSlots.Count == 0)
                return false; // Нет рабочих слотов

            var endTime = timeOfDay.Add(TimeSpan.FromMinutes(durationMinutes));

            // Проверяем, попадает ли время в один из рабочих слотов
            foreach (var slot in daySchedule.TimeSlots)
            {
                var slotStart = ParseTime(slot.StartTime);
                var slotEnd = ParseTime(slot.EndTime);

                if (timeOfDay >= slotStart && endTime <= slotEnd)
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при парсинге графика работы: {WorkScheduleJson}", workScheduleJson);
            return true; // В случае ошибки считаем доступным
        }
    }

    private TimeSpan ParseTime(string timeString)
    {
        if (TimeSpan.TryParse(timeString, out var time))
            return time;

        // Пробуем формат "HH:mm"
        var parts = timeString.Split(':');
        if (parts.Length == 2 && 
            int.TryParse(parts[0], out var hours) && 
            int.TryParse(parts[1], out var minutes))
        {
            return new TimeSpan(hours, minutes, 0);
        }

        return TimeSpan.Zero;
    }

    /// <summary>
    /// Получает доступные временные слоты для сотрудника на указанную дату
    /// </summary>
    public async Task<List<WorkTimeSlot>> GetAvailableTimeSlotsAsync(Guid staffId, DateTime date)
    {
        var slots = new List<WorkTimeSlot>();

        var staff = await _context.Staff
            .Include(s => s.Absences)
            .FirstOrDefaultAsync(s => s.Id == staffId && !s.IsDeleted);

        if (staff == null || !staff.IsActive)
            return slots;

        // Проверяем отпуска
        var activeAbsence = staff.Absences
            .Where(a => !a.IsDeleted && a.IsApproved)
            .FirstOrDefault(a => date >= a.StartDate.Date && date <= a.EndDate.Date);

        if (activeAbsence != null)
            return slots; // В отпуске - нет доступных слотов

        // Получаем рабочие слоты из графика
        if (!string.IsNullOrEmpty(staff.WorkScheduleJson))
        {
            var schedule = JsonSerializer.Deserialize<WorkSchedule>(staff.WorkScheduleJson);
            if (schedule != null && schedule.Days != null)
            {
                var dayOfWeek = (int)date.DayOfWeek;
                var dayIndex = dayOfWeek == 0 ? 6 : dayOfWeek - 1;

                var daySchedule = schedule.Days.FirstOrDefault(d => d.DayOfWeek == dayIndex);
                if (daySchedule != null && daySchedule.IsWorking && daySchedule.TimeSlots != null)
                {
                    foreach (var slot in daySchedule.TimeSlots)
                    {
                        slots.Add(new WorkTimeSlot
                        {
                            StartTime = ParseTime(slot.StartTime),
                            EndTime = ParseTime(slot.EndTime)
                        });
                    }
                }
            }
        }
        else
        {
            // Если график не настроен, возвращаем стандартный рабочий день
            slots.Add(new WorkTimeSlot
            {
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(18, 0, 0)
            });
        }

        // Исключаем занятые слоты (назначения)
        var appointments = await _context.Appointments
            .Where(a => a.StaffId == staffId &&
                       !a.IsDeleted &&
                       a.Status != AppointmentStatus.Cancelled &&
                       a.ScheduledDateTime.Date == date)
            .OrderBy(a => a.ScheduledDateTime)
            .ToListAsync();

        var availableSlots = new List<WorkTimeSlot>();
        foreach (var slot in slots)
        {
            var slotStart = date.Date.Add(slot.StartTime);
            var slotEnd = date.Date.Add(slot.EndTime);

            var currentTime = slotStart;
            while (currentTime < slotEnd)
            {
                var nextAppointment = appointments.FirstOrDefault(a => 
                    a.ScheduledDateTime <= currentTime && 
                    a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > currentTime);

                if (nextAppointment == null)
                {
                    // Находим следующий занятый слот
                    var nextBusy = appointments.FirstOrDefault(a => a.ScheduledDateTime > currentTime);
                    var availableEnd = nextBusy != null 
                        ? nextBusy.ScheduledDateTime 
                        : slotEnd;

                    if (availableEnd > currentTime)
                    {
                        availableSlots.Add(new WorkTimeSlot
                        {
                            StartTime = currentTime.TimeOfDay,
                            EndTime = availableEnd.TimeOfDay
                        });
                    }

                    currentTime = availableEnd;
                }
                else
                {
                    currentTime = nextAppointment.ScheduledDateTime.AddMinutes(nextAppointment.DurationMinutes);
                }
            }
        }

        return availableSlots;
    }
}

public class StaffAvailabilityResult
{
    public bool IsAvailable { get; set; }
    public string? Reason { get; set; }
    public string? AbsenceType { get; set; }
}

// Классы для работы с графиком работы
public class WorkTimeSlot
{
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}

internal class WorkSchedule
{
    public List<DaySchedule>? Days { get; set; }
}

internal class DaySchedule
{
    public int DayOfWeek { get; set; } // 0 = Monday, 6 = Sunday
    public bool IsWorking { get; set; }
    public List<WorkTimeSlotSchedule>? TimeSlots { get; set; }
}

internal class WorkTimeSlotSchedule
{
    public string StartTime { get; set; } = string.Empty; // "HH:mm" format
    public string EndTime { get; set; } = string.Empty; // "HH:mm" format
}










