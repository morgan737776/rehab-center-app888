using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Services;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для уведомлений о выписках и критических ситуациях в стационаре
/// </summary>
public class BedNotificationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ISignalRService _signalRService;
    private readonly ILogger<BedNotificationService> _logger;

    public BedNotificationService(
        RehabCenterDbContext context,
        ISignalRService signalRService,
        ILogger<BedNotificationService> logger)
    {
        _context = context;
        _signalRService = signalRService;
        _logger = logger;
    }

    /// <summary>
    /// Проверка ближайших выписок и отправка уведомлений
    /// </summary>
    public async Task CheckUpcomingDischargesAsync()
    {
        try
        {
            var now = DateTime.UtcNow;
            var in3Days = now.AddDays(3);
            var today = now.Date;

            // Находим заселения с планируемой выпиской в ближайшие 3 дня
            var upcomingDischarges = await _context.BedOccupancies
                .Where(bo => !bo.IsDeleted && 
                       bo.DischargeDate == null &&
                       bo.PlannedDischargeDate.HasValue &&
                       bo.PlannedDischargeDate.Value.Date >= today &&
                       bo.PlannedDischargeDate.Value.Date <= in3Days.Date)
                .Include(bo => bo.Patient)
                .Include(bo => bo.Bed)
                    .ThenInclude(b => b.Ward)
                .ToListAsync();

            _logger.LogInformation("Найдено {Count} ближайших выписок", upcomingDischarges.Count);

            // Группируем по дням до выписки
            foreach (var occupancy in upcomingDischarges)
            {
                var daysUntil = (occupancy.PlannedDischargeDate!.Value.Date - today).Days;
                var createdAt = DateTime.UtcNow;
                var notificationId = Guid.NewGuid().ToString();
                
                // Отправляем уведомление администраторам и регистраторам
                var notification = new
                {
                    id = notificationId,
                    type = daysUntil == 0 ? "error" : daysUntil <= 1 ? "warning" : "info",
                    title = daysUntil == 0 
                        ? "Выписка сегодня!" 
                        : daysUntil == 1 
                            ? "Выписка завтра" 
                            : $"Выписка через {daysUntil} дня",
                    message = $"Пациент {occupancy.Patient.LastName} {occupancy.Patient.FirstName} " +
                             $"выписывается {occupancy.PlannedDischargeDate.Value:dd.MM.yyyy}. " +
                             $"Койка {occupancy.Bed.BedNumber} (Палата {occupancy.Bed.Ward.Name})",
                    patientId = occupancy.PatientId.ToString(),
                    bedId = occupancy.BedId.ToString(),
                    dischargeDate = occupancy.PlannedDischargeDate.Value,
                    daysUntil = daysUntil,
                    timestamp = createdAt,
                    createdAt = createdAt,
                    isRead = false
                };

                // Отправляем всем администраторам и регистраторам
                await _signalRService.NotificationSentToGroupAsync("notifications-staff", notification);

                // Сохраняем уведомление в БД для администраторов
                var adminUsers = await _context.Set<ApplicationUser>()
                    .Where(u => u.IsActive)
                    .Join(_context.Set<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>(),
                        u => u.Id,
                        ur => ur.UserId,
                        (u, ur) => new { u.Id, RoleId = ur.RoleId })
                    .Join(_context.Set<ApplicationRole>().Where(r => r.Name == "Admin" || r.Name == "Registrar"),
                        ur => ur.RoleId,
                        r => r.Id,
                        (ur, r) => ur.Id)
                    .Distinct()
                    .ToListAsync();

                foreach (var userId in adminUsers)
                {
                    var dbNotification = new Notification
                    {
                        UserId = userId,
                        Title = notification.title,
                        Message = notification.message,
                        Type = notification.type,
                        IsRead = false
                    };

                    _context.Notifications.Add(dbNotification);
                }
            }

            if (upcomingDischarges.Any())
            {
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("Уведомления о выписках отправлены");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке ближайших выписок");
        }
    }

    /// <summary>
    /// Проверка критических ситуаций в стационаре
    /// </summary>
    public async Task CheckCriticalSituationsAsync()
    {
        try
        {
            var criticalNotifications = new List<object>();

            // 1. Критическая загрузка коек (более 95%)
            var beds = await _context.Beds
                .Where(b => !b.IsDeleted)
                .Include(b => b.Occupancies.Where(bo => !bo.IsDeleted && bo.DischargeDate == null))
                .ToListAsync();

            var totalBeds = beds.Count;
            var occupiedBeds = beds.Count(b => b.Status == Core.Enums.BedStatus.Occupied);
            var occupancyRate = totalBeds > 0 ? (occupiedBeds / (double)totalBeds) * 100 : 0;

            if (occupancyRate >= 95)
            {
                var createdAt = DateTime.UtcNow;
                criticalNotifications.Add(new
                {
                    id = Guid.NewGuid().ToString(),
                    type = "error",
                    title = "КРИТИЧЕСКАЯ ЗАГРУЗКА КОЕК",
                    message = $"Загрузка стационара составляет {occupancyRate:F1}% ({occupiedBeds}/{totalBeds} коек занято). " +
                             "Требуется срочное вмешательство!",
                    occupancyRate = occupancyRate,
                    occupiedBeds = occupiedBeds,
                    totalBeds = totalBeds,
                    timestamp = createdAt,
                    createdAt = createdAt,
                    isRead = false
                });
            }
            else if (occupancyRate >= 85)
            {
                var createdAt = DateTime.UtcNow;
                criticalNotifications.Add(new
                {
                    id = Guid.NewGuid().ToString(),
                    type = "warning",
                    title = "Высокая загрузка коек",
                    message = $"Загрузка стационара составляет {occupancyRate:F1}% ({occupiedBeds}/{totalBeds} коек занято).",
                    occupancyRate = occupancyRate,
                    occupiedBeds = occupiedBeds,
                    totalBeds = totalBeds,
                    timestamp = createdAt,
                    createdAt = createdAt,
                    isRead = false
                });
            }

            // 2. Длительное пребывание в очереди (более 7 дней)
            var longQueueItems = await _context.BedQueueRequests
                .Where(bqr => !bqr.IsDeleted && 
                       bqr.Status == "Pending" &&
                       (DateTime.UtcNow - bqr.RequestedDate).TotalDays > 7)
                .Include(bqr => bqr.Patient)
                .ToListAsync();

            if (longQueueItems.Any())
            {
                var createdAt = DateTime.UtcNow;
                criticalNotifications.Add(new
                {
                    id = Guid.NewGuid().ToString(),
                    type = "warning",
                    title = "Длительное ожидание в очереди",
                    message = $"В очереди на койко-место {longQueueItems.Count} пациентов ожидают более 7 дней.",
                    queueCount = longQueueItems.Count,
                    timestamp = createdAt,
                    createdAt = createdAt,
                    isRead = false
                });

                // Детали для каждого пациента
                foreach (var item in longQueueItems)
                {
                    var daysWaiting = (DateTime.UtcNow - item.RequestedDate).Days;
                    var detailCreatedAt = DateTime.UtcNow;
                    var detailNotification = new
                    {
                        id = Guid.NewGuid().ToString(),
                        type = daysWaiting > 14 ? "error" : "warning",
                        title = $"Пациент в очереди {daysWaiting} дней",
                        message = $"Пациент {item.Patient.LastName} {item.Patient.FirstName} " +
                                 $"ожидает койко-место уже {daysWaiting} дней (приоритет: {item.Priority})",
                        patientId = item.PatientId.ToString(),
                        queueItemId = item.Id.ToString(),
                        daysWaiting = daysWaiting,
                        priority = item.Priority,
                        timestamp = detailCreatedAt,
                        createdAt = detailCreatedAt,
                        isRead = false
                    };
                    await _signalRService.NotificationSentToGroupAsync("notifications-staff", detailNotification);
                }
            }

            // 3. Палаты с критической загрузкой
            var wards = await _context.Wards
                .Where(w => !w.IsDeleted && w.IsActive)
                .Include(w => w.Beds.Where(b => !b.IsDeleted))
                .ToListAsync();

            foreach (var ward in wards)
            {
                var wardBeds = ward.Beds;
                var wardOccupied = wardBeds.Count(b => b.Status == Core.Enums.BedStatus.Occupied);
                var wardRate = wardBeds.Any() ? (wardOccupied / (double)wardBeds.Count) * 100 : 0;

                if (wardRate >= 100)
                {
                    var createdAt = DateTime.UtcNow;
                    criticalNotifications.Add(new
                    {
                        id = Guid.NewGuid().ToString(),
                        type = "error",
                        title = $"Палата {ward.Name} переполнена",
                        message = $"Палата {ward.Name} полностью занята ({wardOccupied}/{wardBeds.Count} коек).",
                        wardId = ward.Id.ToString(),
                        wardName = ward.Name,
                        occupancyRate = wardRate,
                        timestamp = createdAt,
                        createdAt = createdAt,
                        isRead = false
                    });
                }
            }

            // 4. Койки на обслуживании более 3 дней
            var longMaintenanceBeds = await _context.Beds
                .Where(b => !b.IsDeleted && 
                       b.Status == Core.Enums.BedStatus.Maintenance &&
                       b.UpdatedAt.HasValue &&
                       (DateTime.UtcNow - b.UpdatedAt.Value).TotalDays > 3)
                .Include(b => b.Ward)
                .ToListAsync();

            if (longMaintenanceBeds.Any())
            {
                var createdAt = DateTime.UtcNow;
                criticalNotifications.Add(new
                {
                    id = Guid.NewGuid().ToString(),
                    type = "warning",
                    title = "Койки на длительном обслуживании",
                    message = $"{longMaintenanceBeds.Count} коек находятся на обслуживании более 3 дней.",
                    bedsCount = longMaintenanceBeds.Count,
                    timestamp = createdAt,
                    createdAt = createdAt,
                    isRead = false
                });
            }

            // Отправляем все критические уведомления
            foreach (var notification in criticalNotifications)
            {
                await _signalRService.NotificationSentToGroupAsync("notifications-staff", notification);
            }

                // Сохраняем в БД для администраторов
                if (criticalNotifications.Any())
                {
                    var adminUsers = await _context.Set<ApplicationUser>()
                        .Where(u => u.IsActive)
                    .Join(_context.Set<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>(),
                        u => u.Id,
                        ur => ur.UserId,
                        (u, ur) => new { u.Id, RoleId = ur.RoleId })
                    .Join(_context.Set<ApplicationRole>().Where(r => r.Name == "Admin" || r.Name == "Registrar" || r.Name == "Doctor"),
                        ur => ur.RoleId,
                        r => r.Id,
                        (ur, r) => ur.Id)
                    .Distinct()
                    .ToListAsync();

                foreach (var notification in criticalNotifications)
                {
                    var notificationObj = notification as dynamic;
                    foreach (var userId in adminUsers)
                    {
                        var dbNotification = new Notification
                        {
                            UserId = userId,
                            Title = notificationObj.title?.ToString() ?? "Критическая ситуация",
                            Message = notificationObj.message?.ToString() ?? "Обнаружена критическая ситуация в стационаре",
                            Type = notificationObj.type?.ToString() ?? "warning",
                            IsRead = false
                        };

                        _context.Notifications.Add(dbNotification);
                    }
                }

                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("Проверка критических ситуаций завершена. Найдено {Count} уведомлений", criticalNotifications.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке критических ситуаций");
        }
    }
}

