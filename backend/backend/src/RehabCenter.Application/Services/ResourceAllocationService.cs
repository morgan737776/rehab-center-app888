using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.DTOs.Schedule;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для оптимизации назначения ресурсов
/// </summary>
public interface IResourceAllocationService
{
    /// <summary>
    /// Оптимизировать назначение ресурсов для процедуры
    /// </summary>
    Task<ResourceAllocationResultDto> OptimizeResourceAllocationAsync(ResourceAllocationRequestDto request);
    
    /// <summary>
    /// Проверить доступность ресурсов
    /// </summary>
    Task<ResourceAvailabilityResponseDto> CheckResourceAvailabilityAsync(CheckResourceAvailabilityRequestDto request);
    
    /// <summary>
    /// Получить расписание ресурса
    /// </summary>
    Task<ResourceScheduleDto> GetResourceScheduleAsync(Guid resourceId, DateTime startDate, DateTime endDate);
    
    /// <summary>
    /// Получить календарь ресурсов
    /// </summary>
    Task<ResourceCalendarDto> GetResourceCalendarAsync(DateTime date, List<ResourceType>? resourceTypes = null);
    
    /// <summary>
    /// Найти альтернативные ресурсы
    /// </summary>
    Task<List<ResourceInfoDto>> FindAlternativeResourcesAsync(Guid serviceId, DateTime dateTime, List<Guid> excludedResourceIds);
    
    /// <summary>
    /// Получить статистику загрузки ресурса
    /// </summary>
    Task<ResourceLoadStatisticsDto> GetResourceLoadStatisticsAsync(Guid resourceId, DateTime date);
}

public class ResourceAllocationService : IResourceAllocationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ResourceAllocationService> _logger;

    public ResourceAllocationService(
        RehabCenterDbContext context,
        ILogger<ResourceAllocationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ResourceAllocationResultDto> OptimizeResourceAllocationAsync(ResourceAllocationRequestDto request)
    {
        // Получаем информацию об услуге
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId && !s.IsDeleted);

        if (service == null)
            throw new ArgumentException("Услуга не найдена", nameof(request.ServiceId));

        // Получаем доступные ресурсы требуемых типов
        var availableResources = await _context.Resources
            .AsNoTracking()
            .Where(r => !r.IsDeleted &&
                       r.IsActive &&
                       r.AvailabilityStatus == ResourceAvailabilityStatus.Available &&
                       request.RequiredResourceTypes.Contains(r.ResourceType))
            .ToListAsync();

        // Если указаны предпочтительные ресурсы, добавляем их
        if (request.PreferredResourceIds != null && request.PreferredResourceIds.Any())
        {
            var preferred = await _context.Resources
                .AsNoTracking()
                .Where(r => !r.IsDeleted &&
                           request.PreferredResourceIds.Contains(r.Id))
                .ToListAsync();
            availableResources = availableResources.Union(preferred).ToList();
        }

        var results = new List<ResourceAllocationResultDto>();
        var preferredDateTime = request.PreferredDateTime ?? DateTime.UtcNow;
        var searchStart = preferredDateTime.AddDays(-request.SearchRangeDays / 2);
        var searchEnd = preferredDateTime.AddDays(request.SearchRangeDays / 2);

        // Проверяем доступность для каждого временного слота
        for (var date = searchStart.Date; date <= searchEnd.Date; date = date.AddDays(1))
        {
            var workStart = date.AddHours(9); // 9:00
            var workEnd = date.AddHours(18); // 18:00

            for (var time = workStart; time.AddMinutes(request.DurationMinutes) <= workEnd; time = time.AddMinutes(30))
            {
                var slotEnd = time.AddMinutes(request.DurationMinutes);
                
                // Проверяем доступность всех ресурсов для этого слота
                var availableForSlot = new List<AllocatedResourceDto>();
                var allAvailable = true;

                foreach (var resource in availableResources)
                {
                    var isAvailable = await IsResourceAvailableAsync(resource.Id, time, slotEnd, null);
                    
                    if (isAvailable)
                    {
                        availableForSlot.Add(new AllocatedResourceDto
                        {
                            ResourceId = resource.Id,
                            ResourceName = resource.Name,
                            ResourceType = resource.ResourceType,
                            Role = "Primary",
                            StartTime = time,
                            EndTime = slotEnd
                        });
                    }
                    else
                    {
                        allAvailable = false;
                        break;
                    }
                }

                if (allAvailable && availableForSlot.Count == request.RequiredResourceTypes.Count)
                {
                    var qualityScore = CalculateQualityScore(time, preferredDateTime, availableForSlot);
                    var reasons = GenerateReasons(time, preferredDateTime, availableForSlot);

                    results.Add(new ResourceAllocationResultDto
                    {
                        RecommendedDateTime = time,
                        AllocatedResources = availableForSlot,
                        QualityScore = qualityScore,
                        Reasons = reasons
                    });
                }
            }
        }

        // Сортируем по качеству и возвращаем лучший вариант
        var bestResult = results
            .OrderByDescending(r => r.QualityScore)
            .ThenBy(r => Math.Abs((r.RecommendedDateTime - preferredDateTime).TotalHours))
            .FirstOrDefault();

        if (bestResult == null)
        {
            // Если не нашли идеальный вариант, возвращаем частичное решение
            return new ResourceAllocationResultDto
            {
                RecommendedDateTime = preferredDateTime,
                AllocatedResources = new List<AllocatedResourceDto>(),
                QualityScore = 0,
                Reasons = new List<string> { "Не удалось найти полностью доступные ресурсы в указанном диапазоне" }
            };
        }

        return bestResult;
    }

    public async Task<ResourceAvailabilityResponseDto> CheckResourceAvailabilityAsync(CheckResourceAvailabilityRequestDto request)
    {
        var result = new ResourceAvailabilityResponseDto
        {
            Resources = new List<ResourceAvailabilityDto>()
        };

        foreach (var resourceId in request.ResourceIds)
        {
            var resource = await _context.Resources
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == resourceId && !r.IsDeleted);

            if (resource == null)
                continue;

            var isAvailable = await IsResourceAvailableAsync(
                resourceId,
                request.StartTime,
                request.EndTime,
                request.ExcludeAppointmentId);

            var conflicts = await GetConflictsAsync(
                resourceId,
                request.StartTime,
                request.EndTime,
                request.ExcludeAppointmentId);

            var availableSlots = await FindAvailableSlotsAsync(
                resourceId,
                request.StartTime,
                request.EndTime,
                request.ExcludeAppointmentId);

            result.Resources.Add(new ResourceAvailabilityDto
            {
                ResourceId = resourceId,
                ResourceName = resource.Name,
                ResourceType = resource.ResourceType,
                CurrentStatus = resource.AvailabilityStatus,
                IsAvailable = isAvailable && resource.AvailabilityStatus == ResourceAvailabilityStatus.Available,
                UnavailabilityReason = !isAvailable ? "Ресурс занят в это время" : 
                                      resource.AvailabilityStatus != ResourceAvailabilityStatus.Available ? 
                                      $"Ресурс недоступен: {resource.AvailabilityStatus}" : null,
                Conflicts = conflicts,
                AvailableSlots = availableSlots
            });

            if (!isAvailable || resource.AvailabilityStatus != ResourceAvailabilityStatus.Available)
            {
                result.AllAvailable = false;
                result.UnavailableResourceNames.Add(resource.Name);
            }
        }

        return result;
    }

    public async Task<ResourceScheduleDto> GetResourceScheduleAsync(Guid resourceId, DateTime startDate, DateTime endDate)
    {
        // Используем проекцию для избежания проблем с отсутствующими колонками
        var resourceInfo = await _context.Resources
            .AsNoTracking()
            .Where(r => r.Id == resourceId && !r.IsDeleted)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.ResourceType,
                r.AvailabilityStatus,
                r.Location
            })
            .FirstOrDefaultAsync();

        if (resourceInfo == null)
            throw new ArgumentException("Ресурс не найден", nameof(resourceId));

        // Получаем назначения через AppointmentResource (оптимизировано с проекцией)
        var appointments = await _context.AppointmentResources
            .AsNoTracking()
            .Where(ar => ar.ResourceId == resourceId &&
                        !ar.Appointment.IsDeleted &&
                        ar.Appointment.ScheduledDateTime >= startDate &&
                        ar.Appointment.ScheduledDateTime < endDate)
            .Select(ar => new ResourceAppointmentDto
            {
                AppointmentId = ar.Appointment.Id,
                PatientId = ar.Appointment.PatientId,
                PatientName = $"{ar.Appointment.Patient.LastName} {ar.Appointment.Patient.FirstName} {ar.Appointment.Patient.MiddleName ?? ""}".Trim(),
                ServiceId = ar.Appointment.ServiceId,
                ServiceName = ar.Appointment.Service.Name,
                StaffId = ar.Appointment.StaffId,
                StaffName = $"{ar.Appointment.Staff.LastName} {ar.Appointment.Staff.FirstName} {ar.Appointment.Staff.MiddleName ?? ""}".Trim(),
                ScheduledDateTime = ar.StartTime ?? ar.Appointment.ScheduledDateTime,
                EndDateTime = ar.EndTime ?? ar.Appointment.ScheduledDateTime.AddMinutes(ar.Appointment.DurationMinutes),
                DurationMinutes = ar.Appointment.DurationMinutes,
                Status = ar.Appointment.Status,
                Notes = ar.Notes ?? ar.Appointment.Notes
            })
            .OrderBy(a => a.ScheduledDateTime)
            .ToListAsync();

        // Получаем статистику загрузки
        var statistics = await GetResourceLoadStatisticsAsync(resourceId, startDate);

        return new ResourceScheduleDto
        {
            ResourceId = resourceInfo.Id,
            ResourceName = resourceInfo.Name,
            ResourceType = resourceInfo.ResourceType,
            AvailabilityStatus = resourceInfo.AvailabilityStatus,
            Location = resourceInfo.Location,
            Appointments = appointments,
            LoadStatistics = statistics
        };
    }

    public async Task<ResourceCalendarDto> GetResourceCalendarAsync(DateTime date, List<ResourceType>? resourceTypes = null)
    {
        var startDate = date.Date;
        var endDate = startDate.AddDays(1);

        var query = _context.Resources
            .AsNoTracking()
            .Where(r => !r.IsDeleted && r.IsActive);

        if (resourceTypes != null && resourceTypes.Any())
        {
            // Преобразуем enum в целые числа для сравнения
            // В БД Type хранится как текст ('1', '2', '3'), но EF Core должен автоматически конвертировать
            // Если не работает, используем прямое сравнение через приведение типа
            var resourceTypeInts = resourceTypes.Select(rt => (int)rt).ToList();
            query = query.Where(r => resourceTypeInts.Contains((int)r.ResourceType));
        }

        // Используем проекцию для получения только ID ресурсов, чтобы избежать проблем с отсутствующими колонками
        var resourceIds = await query
            .Select(r => r.Id)
            .ToListAsync();

        var resourceSchedules = new List<ResourceScheduleDto>();
        foreach (var resourceId in resourceIds)
        {
            var schedule = await GetResourceScheduleAsync(resourceId, startDate, endDate);
            resourceSchedules.Add(schedule);
        }

        // Вычисляем статистику
        var totalAppointments = resourceSchedules.Sum(r => r.Appointments.Count);
        var availableResources = resourceSchedules.Count(r => r.AvailabilityStatus == ResourceAvailabilityStatus.Available);
        var busyResources = resourceSchedules.Count(r => r.AvailabilityStatus == ResourceAvailabilityStatus.Busy);
        var maintenanceResources = resourceSchedules.Count(r => r.AvailabilityStatus == ResourceAvailabilityStatus.Maintenance);
        var avgOccupancy = resourceSchedules
            .Where(r => r.LoadStatistics != null)
            .Select(r => r.LoadStatistics!.OccupancyPercentage)
            .DefaultIfEmpty(0)
            .Average();

        return new ResourceCalendarDto
        {
            Date = date,
            Resources = resourceSchedules,
            Statistics = new ResourceCalendarStatisticsDto
            {
                TotalResources = resourceIds.Count,
                AvailableResources = availableResources,
                BusyResources = busyResources,
                MaintenanceResources = maintenanceResources,
                TotalAppointments = totalAppointments,
                AverageOccupancy = avgOccupancy
            }
        };
    }

    public async Task<List<ResourceInfoDto>> FindAlternativeResourcesAsync(
        Guid serviceId,
        DateTime dateTime,
        List<Guid> excludedResourceIds)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && !s.IsDeleted);

        if (service == null)
            return new List<ResourceInfoDto>();

        var slotEnd = dateTime.AddMinutes(service.DurationMinutes);

        // Ищем ресурсы, совместимые с услугой
        var compatibleResources = await _context.Resources
            .AsNoTracking()
            .Where(r => !r.IsDeleted &&
                       r.IsActive &&
                       r.AvailabilityStatus == ResourceAvailabilityStatus.Available &&
                       !excludedResourceIds.Contains(r.Id))
            .ToListAsync();

        var alternatives = new List<ResourceInfoDto>();

        foreach (var resource in compatibleResources)
        {
            var isAvailable = await IsResourceAvailableAsync(resource.Id, dateTime, slotEnd, null);
            if (isAvailable)
            {
                alternatives.Add(new ResourceInfoDto
                {
                    ResourceId = resource.Id,
                    ResourceName = resource.Name,
                    ResourceType = resource.ResourceType,
                    Role = "Primary"
                });
            }
        }

        return alternatives.OrderBy(r => r.ResourceName).ToList();
    }

    public async Task<ResourceLoadStatisticsDto> GetResourceLoadStatisticsAsync(Guid resourceId, DateTime date)
    {
        var startDate = date.Date;
        var endDate = startDate.AddDays(1);

        // Получаем все назначения за день
        var appointments = await _context.AppointmentResources
            .AsNoTracking()
            .Where(ar => ar.ResourceId == resourceId &&
                        !ar.Appointment.IsDeleted &&
                        ar.Appointment.Status != AppointmentStatus.Cancelled &&
                        ar.Appointment.ScheduledDateTime >= startDate &&
                        ar.Appointment.ScheduledDateTime < endDate)
            .Include(ar => ar.Appointment)
            .ToListAsync();

        var totalBookedTime = appointments.Sum(a => a.Appointment.DurationMinutes);
        var workHours = 9; // 9:00 - 18:00
        var totalAvailableTime = workHours * 60; // в минутах
        var bookedSlots = appointments.Count;
        var totalSlots = (workHours * 60) / 30; // слоты по 30 минут

        return new ResourceLoadStatisticsDto
        {
            Date = date,
            TotalSlots = totalSlots,
            BookedSlots = bookedSlots,
            AvailableSlots = totalSlots - bookedSlots,
            OccupancyPercentage = totalSlots > 0 ? (bookedSlots / (double)totalSlots) * 100 : 0,
            TotalBookedTime = TimeSpan.FromMinutes(totalBookedTime),
            TotalAvailableTime = TimeSpan.FromMinutes(totalAvailableTime)
        };
    }

    // Приватные методы

    private async Task<bool> IsResourceAvailableAsync(
        Guid resourceId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeAppointmentId)
    {
        // Проверяем статус ресурса
        var resource = await _context.Resources
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == resourceId && !r.IsDeleted);

        if (resource == null || resource.AvailabilityStatus != ResourceAvailabilityStatus.Available)
            return false;

        // Проверяем конфликты через AppointmentResource
        var hasConflict = await _context.AppointmentResources
            .AsNoTracking()
            .AnyAsync(ar => ar.ResourceId == resourceId &&
                           !ar.Appointment.IsDeleted &&
                           ar.Appointment.Status != AppointmentStatus.Cancelled &&
                           (excludeAppointmentId == null || ar.AppointmentId != excludeAppointmentId) &&
                           ((ar.StartTime ?? ar.Appointment.ScheduledDateTime) < endTime &&
                            (ar.EndTime ?? ar.Appointment.ScheduledDateTime.AddMinutes(ar.Appointment.DurationMinutes)) > startTime));

        // Также проверяем через старую связь ResourceId (для обратной совместимости)
        if (!hasConflict)
        {
            hasConflict = await _context.Appointments
                .AsNoTracking()
                .AnyAsync(a => a.ResourceId == resourceId &&
                              !a.IsDeleted &&
                              a.Status != AppointmentStatus.Cancelled &&
                              (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
                              a.ScheduledDateTime < endTime &&
                              a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > startTime);
        }

        return !hasConflict;
    }

    private async Task<List<ConflictAppointmentDto>> GetConflictsAsync(
        Guid resourceId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeAppointmentId)
    {
        var conflicts = await _context.AppointmentResources
            .AsNoTracking()
            .Where(ar => ar.ResourceId == resourceId &&
                        !ar.Appointment.IsDeleted &&
                        ar.Appointment.Status != AppointmentStatus.Cancelled &&
                        (excludeAppointmentId == null || ar.AppointmentId != excludeAppointmentId) &&
                        ((ar.StartTime ?? ar.Appointment.ScheduledDateTime) < endTime &&
                         (ar.EndTime ?? ar.Appointment.ScheduledDateTime.AddMinutes(ar.Appointment.DurationMinutes)) > startTime))
            .Include(ar => ar.Appointment)
                .ThenInclude(a => a.Patient)
            .Include(ar => ar.Appointment)
                .ThenInclude(a => a.Service)
            .Select(ar => new ConflictAppointmentDto
            {
                AppointmentId = ar.Appointment.Id,
                StartTime = ar.StartTime ?? ar.Appointment.ScheduledDateTime,
                EndTime = ar.EndTime ?? ar.Appointment.ScheduledDateTime.AddMinutes(ar.Appointment.DurationMinutes),
                PatientName = $"{ar.Appointment.Patient.LastName} {ar.Appointment.Patient.FirstName}",
                ServiceName = ar.Appointment.Service.Name,
                Status = ar.Appointment.Status
            })
            .ToListAsync();

        return conflicts;
    }

    private async Task<List<AvailableSlotDto>> FindAvailableSlotsAsync(
        Guid resourceId,
        DateTime preferredStart,
        DateTime preferredEnd,
        Guid? excludeAppointmentId)
    {
        var slots = new List<AvailableSlotDto>();
        var workStart = preferredStart.Date.AddHours(9);
        var workEnd = preferredStart.Date.AddHours(18);
        var slotDuration = 30; // минут

        for (var time = workStart; time.AddMinutes(slotDuration) <= workEnd; time = time.AddMinutes(30))
        {
            var slotEnd = time.AddMinutes(slotDuration);
            
            // Пропускаем если слот не пересекается с предпочтительным временем
            if (slotEnd <= preferredStart || time >= preferredEnd)
                continue;

            var isAvailable = await IsResourceAvailableAsync(resourceId, time, slotEnd, excludeAppointmentId);
            if (isAvailable)
            {
                var priority = CalculateSlotPriority(time, preferredStart);
                slots.Add(new AvailableSlotDto
                {
                    StartTime = time,
                    EndTime = slotEnd,
                    DurationMinutes = slotDuration,
                    Priority = priority,
                    Reason = GetSlotReason(priority, time, preferredStart)
                });
            }
        }

        return slots.OrderBy(s => s.Priority == "high" ? 0 : s.Priority == "medium" ? 1 : 2)
                   .ThenBy(s => Math.Abs((s.StartTime - preferredStart).TotalMinutes))
                   .Take(10)
                   .ToList();
    }

    private int CalculateResourcePriority(Resource resource, List<Guid>? preferredIds, DateTime slotTime, DateTime preferredTime)
    {
        var priority = 5; // базовый приоритет

        // Предпочтительные ресурсы получают +3
        if (preferredIds != null && preferredIds.Contains(resource.Id))
            priority += 3;

        // Близость к предпочтительному времени
        var timeDiff = Math.Abs((slotTime - preferredTime).TotalHours);
        if (timeDiff < 1) priority += 2;
        else if (timeDiff < 3) priority += 1;

        return Math.Min(10, Math.Max(1, priority));
    }

    private int CalculateQualityScore(DateTime slotTime, DateTime preferredTime, List<AllocatedResourceDto> resources)
    {
        var score = 50; // базовый балл

        // Близость к предпочтительному времени (до 30 баллов)
        var timeDiff = Math.Abs((slotTime - preferredTime).TotalHours);
        if (timeDiff < 1) score += 30;
        else if (timeDiff < 3) score += 20;
        else if (timeDiff < 6) score += 10;

        // Количество ресурсов (до 20 баллов)
        score += Math.Min(20, resources.Count * 5);

        return Math.Min(100, score);
    }

    private List<string> GenerateReasons(DateTime slotTime, DateTime preferredTime, List<AllocatedResourceDto> resources)
    {
        var reasons = new List<string>();

        var timeDiff = Math.Abs((slotTime - preferredTime).TotalHours);
        if (timeDiff < 1)
            reasons.Add("Идеальное время (в пределах часа от предпочтительного)");
        else if (timeDiff < 3)
            reasons.Add("Хорошее время (в пределах 3 часов)");

        reasons.Add($"Найдено {resources.Count} доступных ресурсов");

        return reasons;
    }

    private string CalculateSlotPriority(DateTime slotTime, DateTime preferredTime)
    {
        var diff = Math.Abs((slotTime - preferredTime).TotalHours);
        if (diff < 1) return "high";
        if (diff < 3) return "medium";
        return "low";
    }

    private string GetSlotReason(string priority, DateTime slotTime, DateTime preferredTime)
    {
        if (priority == "high") return "Идеальное время";
        if (priority == "medium") return "Близко к предпочтительному времени";
        return "Доступное время";
    }
}



