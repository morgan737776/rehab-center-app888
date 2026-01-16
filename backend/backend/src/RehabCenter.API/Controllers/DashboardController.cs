using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<DashboardController> _logger;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public DashboardController(
        RehabCenterDbContext context,
        ILogger<DashboardController> logger,
        ICacheService cache,
        IConfiguration configuration,
        IServiceScopeFactory serviceScopeFactory)
    {
        _context = context;
        _logger = logger;
        _cache = cache;
        _configuration = configuration;
        _serviceScopeFactory = serviceScopeFactory;
    }

    /// <summary>
    /// Получить критические статистики (быстрые, < 100ms)
    /// ✅ ЭТАП 2: Использует Materialized View для оптимизации
    /// </summary>
    [HttpGet("critical")]
    [ResponseCache(Duration = 30)]
    public async Task<IActionResult> GetCriticalStats()
    {
        var cacheKey = "dashboard:critical";
        var cached = await _cache.GetAsync<object>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }

        try
        {
            // ✅ ЭТАП 2: Используем Materialized View вместо сложных запросов
            // Используем прямой SQL запрос для Materialized View
            var stats = await _context.Database
                .SqlQueryRaw<RehabCenter.Application.DTOs.Dashboard.DashboardStatsDto>(
                    "SELECT * FROM public.\"DashboardStats\" LIMIT 1")
                .FirstOrDefaultAsync();

            if (stats != null)
            {
                var result = new
                {
                    activePatients = stats.ActivePatients,
                    todayAppointments = stats.TodayAppointments,
                    availableBeds = stats.AvailableBeds,
                    activeRehabCourses = stats.ActiveRehabCourses,
                    totalPatients = stats.TotalPatients,
                    totalStaff = stats.TotalStaff,
                    lastUpdated = stats.LastUpdated,
                    timestamp = DateTime.UtcNow
                };

                await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(1));
                return Ok(result);
            }

            // Fallback: если Materialized View еще не создан, используем старый метод
            var today = DateTime.UtcNow.Date;
            var todayStart = today;
            var todayEnd = today.AddDays(1).AddTicks(-1);

            var fallbackStats = await Task.WhenAll(
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Patients.AsNoTracking().CountAsync(p => 
                        !p.IsDeleted && 
                        (p.RehabilitationCourses.Any(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active) ||
                         p.Appointments.Any(a => !a.IsDeleted && a.ScheduledDateTime >= todayStart && a.ScheduledDateTime < todayEnd)));
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Appointments.AsNoTracking().CountAsync(a =>
                        !a.IsDeleted &&
                        a.ScheduledDateTime >= todayStart &&
                        a.ScheduledDateTime < todayEnd &&
                        a.Status != Core.Enums.AppointmentStatus.Cancelled);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Beds.AsNoTracking().CountAsync(b => 
                        !b.IsDeleted && 
                        !b.Occupancies.Any(bo => !bo.IsDeleted && bo.DischargeDate == null));
                })
            );

            var fallbackResult = new
            {
                activePatients = fallbackStats[0],
                todayAppointments = fallbackStats[1],
                availableBeds = fallbackStats[2],
                timestamp = DateTime.UtcNow
            };

            await _cache.SetAsync(cacheKey, fallbackResult, TimeSpan.FromMinutes(1));
            return Ok(fallbackResult);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to gather critical dashboard stats. Returning fallback values.");
            return Ok(new
            {
                activePatients = 0,
                todayAppointments = 0,
                availableBeds = 0,
                timestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Получить аналитику (тяжелые запросы, может занять секунды)
    /// </summary>
    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var today = DateTime.UtcNow.Date;
        var start = startDate?.Date ?? today.AddDays(-30); // По умолчанию последние 30 дней
        var end = endDate?.Date ?? today;

        var cacheKey = $"dashboard:analytics:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
        var cacheTTL = TimeSpan.FromMinutes(30); // Аналитика кешируется дольше

        var cached = await _cache.GetAsync<object>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }

        try
        {
            // Тяжелая аналитика - выполняем параллельно
            var courseStatusTask = _context.RehabilitationCourses
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .GroupBy(c => c.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();
                
            var appointmentStatusTask = _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted &&
                           a.ScheduledDateTime.Date >= start &&
                           a.ScheduledDateTime.Date <= end)
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();
                
            var monthlyAppointmentsTask = _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted &&
                           a.ScheduledDateTime.Date >= start &&
                           a.ScheduledDateTime.Date <= end)
                .GroupBy(a => new { Year = a.ScheduledDateTime.Year, Month = a.ScheduledDateTime.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Count = g.Count()
                })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToListAsync();
            
            await Task.WhenAll(courseStatusTask, appointmentStatusTask, monthlyAppointmentsTask);
            
            var analytics = new object[]
            {
                await courseStatusTask,
                await appointmentStatusTask,
                await monthlyAppointmentsTask
            };

            var result = new
            {
                courseStatusBreakdown = analytics[0],
                appointmentStatusBreakdown = analytics[1],
                monthlyAppointments = analytics[2],
                dateRange = new { Start = start, End = end },
                timestamp = DateTime.UtcNow
            };

            await _cache.SetAsync(cacheKey, result, cacheTTL);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to gather dashboard analytics. Returning empty data.");
            return Ok(new
            {
                courseStatusBreakdown = Array.Empty<object>(),
                appointmentStatusBreakdown = Array.Empty<object>(),
                monthlyAppointments = Array.Empty<object>(),
                dateRange = new { Start = start, End = end },
                timestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Получить полную статистику (обратная совместимость)
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var today = DateTime.UtcNow.Date;
        var start = startDate?.Date ?? today;
        var end = endDate?.Date ?? today;

        // Кэш ключ на основе диапазона дат
        // Кэширование агрегатов: статистика дашборда кэшируется на 10 минут (увеличено для снижения нагрузки)
        var cacheKey = $"dashboard:stats:{start:yyyy-MM-dd}:{end:yyyy-MM-dd}";
        var cacheTTL = TimeSpan.FromMinutes(10); // Увеличено с 5 до 10 минут для снижения нагрузки на БД
        
        // ВРЕМЕННО: Отключаем кэш для диагностики
        // Проверяем кэш
        // var cached = await _cache.GetAsync<object>(cacheKey);
        // if (cached != null)
        // {
        //     _logger.LogDebug("Returning cached dashboard stats for key: {CacheKey}", cacheKey);
        //     return Ok(cached);
        // }
        
        _logger.LogInformation("Calculating fresh dashboard stats (cache disabled for debugging)...");

        try
        {
            // ОПТИМИЗАЦИЯ: Выполняем все запросы параллельно для уменьшения общего времени ответа
            var todayStart = today;
            var todayEnd = today.AddDays(1).AddTicks(-1);
            var now = DateTime.UtcNow;

            // Дополнительная диагностика: проверяем общее количество записей
            var allPatientsCount = await _context.Patients.AsNoTracking().IgnoreQueryFilters().CountAsync();
            var allCoursesCount = await _context.RehabilitationCourses.AsNoTracking().IgnoreQueryFilters().CountAsync();
            var allStaffCount = await _context.Staff.AsNoTracking().IgnoreQueryFilters().CountAsync();
            var activePatientsCount = await _context.Patients.AsNoTracking().CountAsync(p => !p.IsDeleted);
            var activeCoursesCount = await _context.RehabilitationCourses.AsNoTracking().CountAsync(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active);
            var activeStaffCount = await _context.Staff.AsNoTracking().CountAsync(s => !s.IsDeleted && s.IsActive);
            _logger.LogWarning(
                "🔍 Database totals - All Patients: {AllPatients}, All Courses: {AllCourses}, All Staff: {AllStaff} | " +
                "Active Patients: {ActivePatients}, Active Courses: {ActiveCourses}, Active Staff: {ActiveStaff}",
                allPatientsCount, allCoursesCount, allStaffCount, activePatientsCount, activeCoursesCount, activeStaffCount);

            // ИСПРАВЛЕНИЕ: Используем отдельные контексты для параллельных запросов
            // EF Core DbContext не является thread-safe и не может обрабатывать несколько операций одновременно
            var basicStatsTask = Task.WhenAll(
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Patients.AsNoTracking().CountAsync(p => !p.IsDeleted);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    // Используем IgnoreQueryFilters() чтобы явно указать фильтр, так как HasQueryFilter уже установлен
                    return await context.Staff.AsNoTracking().IgnoreQueryFilters().CountAsync(s => !s.IsDeleted && s.IsActive);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.RehabilitationCourses.AsNoTracking().CountAsync(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.BedOccupancies.AsNoTracking().CountAsync(b => !b.IsDeleted && b.DischargeDate == null);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Beds.AsNoTracking().CountAsync(b => !b.IsDeleted);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.RehabilitationCourses.AsNoTracking().CountAsync(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Completed);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.WaitingListEntries.AsNoTracking().CountAsync(w => !w.IsDeleted && w.IsActive);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.MobileBrigades.AsNoTracking().CountAsync(b => !b.IsDeleted && b.IsActive);
                })
            );

            var appointmentStatsTask = Task.WhenAll(
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Appointments.AsNoTracking().CountAsync(a => !a.IsDeleted &&
                           a.ScheduledDateTime.Date >= start &&
                           a.ScheduledDateTime.Date <= end &&
                           a.Status != Core.Enums.AppointmentStatus.Cancelled);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Appointments.AsNoTracking().CountAsync(a => !a.IsDeleted &&
                        a.ScheduledDateTime >= todayStart &&
                        a.ScheduledDateTime < todayEnd &&
                        a.Status != Core.Enums.AppointmentStatus.Cancelled);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Appointments.AsNoTracking().CountAsync(a => !a.IsDeleted &&
                        a.ScheduledDateTime >= now &&
                        a.Status == Core.Enums.AppointmentStatus.Scheduled);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.CallRecords.AsNoTracking().CountAsync(c => !c.IsDeleted && c.CallDateTime.Date == today);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.CommitteeAppointments.AsNoTracking().CountAsync(c => !c.IsDeleted && c.ScheduledDateTime.Date == today);
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.MobileVisits.AsNoTracking().CountAsync(m => !m.IsDeleted && m.ScheduledDateTime.Date == today);
                })
            );

            // Назначения на сегодня (детали) - используем проекцию вместо Include
            var todayAppointmentsTask = _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted &&
                           a.ScheduledDateTime >= todayStart &&
                           a.ScheduledDateTime < todayEnd &&
                           a.Status != Core.Enums.AppointmentStatus.Cancelled)
                .OrderBy(a => a.ScheduledDateTime)
                .Take(10)
                .Select(a => new
                {
                    a.Id,
                    PatientName = a.Patient.FirstName + " " + a.Patient.LastName,
                    StaffName = a.Staff.FirstName + " " + a.Staff.LastName,
                    ServiceName = a.Service.Name,
                    a.ScheduledDateTime,
                    Status = a.Status.ToString()
                })
                .ToListAsync();

            // Статистика по статусам курсов и назначений - параллельно с отдельными контекстами
            var breakdownStatsTask = Task.WhenAll(
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.RehabilitationCourses
                        .AsNoTracking()
                        .Where(c => !c.IsDeleted)
                        .GroupBy(c => c.Status)
                        .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                        .ToListAsync();
                }),
                Task.Run(async () => {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
                    return await context.Appointments
                        .AsNoTracking()
                        .Where(a => !a.IsDeleted && 
                                   a.ScheduledDateTime.Date >= start && 
                                   a.ScheduledDateTime.Date <= end)
                        .GroupBy(a => a.Status)
                        .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                        .ToListAsync();
                })
            );

            // Ждем завершения всех параллельных запросов
            var basicStatsResults = await basicStatsTask;
            var appointmentStatsResults = await appointmentStatsTask;
            var todayAppointments = await todayAppointmentsTask;
            var breakdownStatsResults = await breakdownStatsTask;

            // Распаковываем результаты
            var totalPatients = (int)basicStatsResults[0];
            var totalStaff = (int)basicStatsResults[1];
            var activeCourses = (int)basicStatsResults[2];
            var occupiedBeds = (int)basicStatsResults[3];
            var totalBeds = (int)basicStatsResults[4];
            var completedCourses = (int)basicStatsResults[5];
            var waitingListEntries = (int)basicStatsResults[6];
            var activeMobileBrigades = (int)basicStatsResults[7];
            
            // Детальное логирование результатов запросов
            _logger.LogWarning(
                "🔍 CountAsync results: [0]Patients={Patients}, [1]Staff={Staff}, [2]ActiveCourses={ActiveCourses}, " +
                "[3]OccupiedBeds={OccupiedBeds}, [4]TotalBeds={TotalBeds}, [5]CompletedCourses={CompletedCourses}, " +
                "[6]WaitingList={WaitingList}, [7]MobileBrigades={MobileBrigades}",
                totalPatients, totalStaff, activeCourses, occupiedBeds, totalBeds, completedCourses, 
                waitingListEntries, activeMobileBrigades);

            var appointmentsInRange = (int)appointmentStatsResults[0];
            var appointmentsToday = (int)appointmentStatsResults[1];
            var pendingAppointments = (int)appointmentStatsResults[2];
            var callRecordsToday = (int)appointmentStatsResults[3];
            var committeeAppointmentsToday = (int)appointmentStatsResults[4];
            var mobileVisitsToday = (int)appointmentStatsResults[5];

            var courseStatusBreakdown = breakdownStatsResults[0];
            var appointmentStatusBreakdown = breakdownStatsResults[1];

            // Логируем полученные значения для диагностики
            _logger.LogWarning(
                "🔍 Dashboard stats calculated: Patients={Patients}, Staff={Staff}, ActiveCourses={ActiveCourses}, " +
                "OccupiedBeds={OccupiedBeds}, TotalBeds={TotalBeds}, AppointmentsToday={AppointmentsToday}, " +
                "CompletedCourses={CompletedCourses}, WaitingList={WaitingList}, MobileBrigades={MobileBrigades}",
                totalPatients, totalStaff, activeCourses, occupiedBeds, totalBeds, appointmentsToday, 
                completedCourses, waitingListEntries, activeMobileBrigades);

            var stats = new
            {
                TotalPatients = totalPatients,
                AppointmentsToday = appointmentsToday,
                AppointmentsInRange = appointmentsInRange,
                TotalStaff = totalStaff,
                ActiveCourses = activeCourses,
                CompletedCourses = completedCourses,
                OccupiedBeds = occupiedBeds,
                TotalBeds = totalBeds,
                PendingAppointments = pendingAppointments,
                TodayAppointments = todayAppointments,
                // Социальный мониторинг
                CallRecordsToday = callRecordsToday,
                WaitingListEntries = waitingListEntries,
                CommitteeAppointmentsToday = committeeAppointmentsToday,
                // Мобильная реабилитация
                MobileVisitsToday = mobileVisitsToday,
                ActiveMobileBrigades = activeMobileBrigades,
                // Детальная статистика
                CourseStatusBreakdown = courseStatusBreakdown,
                AppointmentStatusBreakdown = appointmentStatusBreakdown,
                DateRange = new
                {
                    Start = start,
                    End = end
                }
            };

            // Кэшируем статистику с TTL 5 минут (кэширование агрегатов)
            await _cache.SetAsync(cacheKey, stats, cacheTTL);

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to gather dashboard stats. Returning fallback values.");
            var fallback = new
            {
                TotalPatients = 0,
                AppointmentsToday = 0,
                AppointmentsInRange = 0,
                TotalStaff = 0,
                ActiveCourses = 0,
                CompletedCourses = 0,
                OccupiedBeds = 0,
                TotalBeds = 0,
                PendingAppointments = 0,
                TodayAppointments = Array.Empty<object>(),
                CallRecordsToday = 0,
                WaitingListEntries = 0,
                CommitteeAppointmentsToday = 0,
                MobileVisitsToday = 0,
                ActiveMobileBrigades = 0,
                CourseStatusBreakdown = Array.Empty<object>(),
                AppointmentStatusBreakdown = Array.Empty<object>(),
                DateRange = new
                {
                    Start = start,
                    End = end
                }
            };
            return Ok(fallback);
        }
    }

    /// <summary>
    /// Очистить кэш статистики dashboard
    /// </summary>
    [HttpPost("stats/clear-cache")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> ClearCache()
    {
        try
        {
            await _cache.RemoveByPatternAsync("dashboard:stats:*");
            _logger.LogInformation("Dashboard stats cache cleared");
            return Ok(new { message = "Кэш статистики очищен" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear dashboard cache");
            return StatusCode(500, new { message = "Ошибка при очистке кэша", error = ex.Message });
        }
    }
}


