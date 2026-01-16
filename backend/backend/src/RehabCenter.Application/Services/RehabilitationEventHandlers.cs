using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Events.Rehabilitation;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Обработчики событий реабилитации для отправки уведомлений
/// Вызывается после сохранения событий в Marten
/// </summary>
public class RehabilitationEventHandlers
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabilitationEventHandlers> _logger;

    public RehabilitationEventHandlers(
        RehabCenterDbContext context,
        ILogger<RehabilitationEventHandlers> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Обработка события WorkloadChanged для отправки уведомлений
    /// </summary>
    public async Task HandleWorkloadChangedAsync(
        WorkloadChanged evt,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Получаем информацию о курсе и пациенте
            var course = await _context.RehabilitationCourses
                .AsNoTracking()
                .Include(c => c.Patient)
                .FirstOrDefaultAsync(c => c.Id == evt.CourseId && !c.IsDeleted, cancellationToken);

            if (course == null)
            {
                _logger.LogWarning("Курс реабилитации {CourseId} не найден для отправки уведомления", evt.CourseId);
                return;
            }

            var patientName = $"{course.Patient.LastName} {course.Patient.FirstName} {course.Patient.MiddleName ?? ""}".Trim();

            // Получаем сотрудников, назначенных для работы с этим пациентом (через назначения)
            var staffIds = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.CourseId == evt.CourseId && !a.IsDeleted && a.StaffId != Guid.Empty)
                .Select(a => a.StaffId)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (!staffIds.Any())
            {
                _logger.LogDebug("Не найдено назначенных сотрудников для курса {CourseId}", evt.CourseId);
                return;
            }

            // Получаем информацию о сотрудниках
            var staffMembers = await _context.Staff
                .AsNoTracking()
                .Where(s => staffIds.Contains(s.Id) && !s.IsDeleted && s.IsActive)
                .Select(s => new { s.Id, s.UserId })
                .ToListAsync(cancellationToken);

            // Отправляем уведомления через SignalR
            // Примечание: Реальная отправка уведомлений должна быть реализована через ISignalRNotificationService
            // или через интеграцию в API слое после сохранения событий
            _logger.LogInformation(
                "Событие WorkloadChanged для курса {CourseId}. Должны быть отправлены уведомления {StaffCount} сотрудникам. " +
                "Сообщение: Внимание: нагрузка на пациента {PatientName} изменена. Причина: {Reason}",
                evt.CourseId, staffMembers.Count, patientName, evt.Reason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Ошибка при отправке уведомления об изменении нагрузки для курса {CourseId}: {ErrorMessage}",
                evt.CourseId, ex.Message);
            // Не бросаем исключение, чтобы не блокировать обработку событий
        }
    }
}

