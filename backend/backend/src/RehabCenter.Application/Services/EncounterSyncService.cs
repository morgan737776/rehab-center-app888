using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Core.Exceptions;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация сервиса синхронизации жизненного цикла Encounter с Appointment
/// </summary>
public class EncounterSyncService : IEncounterSyncService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<EncounterSyncService> _logger;

    public EncounterSyncService(
        RehabCenterDbContext context,
        ILogger<EncounterSyncService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> SyncUpdateAsync(
        Guid appointmentId,
        DateTime? newScheduledDateTime = null,
        Guid? newStaffId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем, можно ли изменять
            var canModify = await CanModifyAppointmentAsync(appointmentId, cancellationToken);
            if (!canModify)
            {
                var blockingEncounter = await _context.Encounters
                    .Include(e => e.Documents)
                    .FirstOrDefaultAsync(
                        e => e.AppointmentId == appointmentId && !e.IsDeleted,
                        cancellationToken);

                var signedDocs = blockingEncounter?.Documents
                    .Where(d => !d.IsDeleted && d.IsSigned)
                    .Select(d => d.Title)
                    .ToList() ?? new List<string>();

                _logger.LogWarning(
                    "Cannot modify Appointment {AppointmentId}: signed documents exist: {Documents}",
                    appointmentId, string.Join(", ", signedDocs));

                throw new BusinessRuleException(
                    "APPOINTMENT_MODIFICATION_BLOCKED",
                    $"Нельзя изменить назначение: существуют подписанные медицинские документы: {string.Join(", ", signedDocs)}",
                    new { AppointmentId = appointmentId, BlockingDocuments = signedDocs });
            }

            // Находим Appointment и связанный Encounter
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.Id == appointmentId && !a.IsDeleted, cancellationToken);

            if (appointment == null)
            {
                _logger.LogWarning("Appointment {AppointmentId} not found", appointmentId);
                return false;
            }

            // Ищем связанный Encounter
            var encounter = await _context.Encounters
                .FirstOrDefaultAsync(
                    e => e.AppointmentId == appointmentId && !e.IsDeleted,
                    cancellationToken);

            if (encounter == null)
            {
                _logger.LogInformation(
                    "No Encounter found for Appointment {AppointmentId}, creating new one",
                    appointmentId);

                // Создаем новый Encounter, если его нет
                encounter = new Encounter
                {
                    PatientId = appointment.PatientId,
                    StaffId = newStaffId ?? appointment.StaffId,
                    StartTime = newScheduledDateTime ?? appointment.ScheduledDateTime,
                    Type = EncounterType.Visit,
                    Class = EncounterClass.Ambulatory,
                    Status = EncounterStatus.Scheduled,
                    AppointmentId = appointmentId,
                    ChiefComplaint = appointment.Notes
                };

                _context.Encounters.Add(encounter);
            }
            else
            {
                // Обновляем существующий Encounter
                if (newScheduledDateTime.HasValue)
                {
                    encounter.StartTime = newScheduledDateTime.Value;
                }

                if (newStaffId.HasValue)
                {
                    encounter.StaffId = newStaffId.Value;
                }

                // Обновляем статус в зависимости от статуса Appointment
                if (appointment.Status == AppointmentStatus.Scheduled)
                {
                    encounter.Status = EncounterStatus.Scheduled;
                }
                else if (appointment.Status == AppointmentStatus.InProgress)
                {
                    encounter.Status = EncounterStatus.InProgress;
                }
                else if (appointment.Status == AppointmentStatus.Completed)
                {
                    encounter.Status = EncounterStatus.Completed;
                    encounter.EndTime = DateTime.UtcNow;
                }

                encounter.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully synced Encounter for Appointment {AppointmentId}",
                appointmentId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error syncing Encounter for Appointment {AppointmentId}",
                appointmentId);
            throw;
        }
    }

    public async Task<EncounterCancellationResult> SyncCancellationAsync(
        Guid appointmentId,
        string? cancellationReason = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем наличие подписанных документов
            var encounter = await _context.Encounters
                .Include(e => e.Documents)
                .FirstOrDefaultAsync(
                    e => e.AppointmentId == appointmentId && !e.IsDeleted,
                    cancellationToken);

            if (encounter == null)
            {
                _logger.LogInformation(
                    "No Encounter found for Appointment {AppointmentId}, cancellation not needed",
                    appointmentId);
                return new EncounterCancellationResult { CanCancel = true };
            }

            // Проверяем наличие подписанных документов
            var signedDocuments = encounter.Documents
                .Where(d => !d.IsDeleted && d.IsSigned)
                .ToList();

            if (signedDocuments.Any())
            {
                var blockingDocTitles = signedDocuments
                    .Select(d => d.Title)
                    .ToList();

                _logger.LogWarning(
                    "Cannot cancel Encounter {EncounterId} for Appointment {AppointmentId}: " +
                    "signed documents exist: {Documents}",
                    encounter.Id, appointmentId, string.Join(", ", blockingDocTitles));

                // V3.0: Бросаем BusinessRuleException вместо возврата результата
                throw new BusinessRuleException(
                    "APPOINTMENT_CANCELLATION_BLOCKED",
                    $"Нельзя отменить прием с подписанными документами: {string.Join(", ", blockingDocTitles)}",
                    new { AppointmentId = appointmentId, EncounterId = encounter.Id, BlockingDocuments = blockingDocTitles });
            }

            // Отменяем Encounter
            encounter.Status = EncounterStatus.Cancelled;
            encounter.EndTime = DateTime.UtcNow;
            encounter.UpdatedAt = DateTime.UtcNow;

            // Отменяем все незавершенные назначения
            var activeOrders = await _context.ClinicalOrders
                .Where(o => o.EncounterId == encounter.Id &&
                           !o.IsDeleted &&
                           o.Status != OrderStatus.Cancelled &&
                           o.Status != OrderStatus.Completed)
                .ToListAsync(cancellationToken);

            foreach (var order in activeOrders)
            {
                order.Status = OrderStatus.Cancelled;
                order.CancellationReason = cancellationReason ?? "Appointment cancelled";
                order.CancelledAt = DateTime.UtcNow;
                order.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully cancelled Encounter {EncounterId} for Appointment {AppointmentId}",
                encounter.Id, appointmentId);

            return new EncounterCancellationResult { CanCancel = true };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error cancelling Encounter for Appointment {AppointmentId}",
                appointmentId);
            throw;
        }
    }

    public async Task<bool> SyncNoShowAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var encounter = await _context.Encounters
                .FirstOrDefaultAsync(
                    e => e.AppointmentId == appointmentId && !e.IsDeleted,
                    cancellationToken);

            if (encounter == null)
            {
                _logger.LogWarning(
                    "No Encounter found for Appointment {AppointmentId}",
                    appointmentId);
                return false;
            }

            // Закрываем Encounter со статусом "Неявка"
            encounter.Status = EncounterStatus.Cancelled;
            encounter.EndTime = DateTime.UtcNow;
            encounter.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully marked Encounter {EncounterId} as No-Show for Appointment {AppointmentId}",
                encounter.Id, appointmentId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error syncing No-Show for Appointment {AppointmentId}",
                appointmentId);
            throw;
        }
    }

    public async Task<bool> CanModifyAppointmentAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var encounter = await _context.Encounters
                .Include(e => e.Documents)
                .FirstOrDefaultAsync(
                    e => e.AppointmentId == appointmentId && !e.IsDeleted,
                    cancellationToken);

            if (encounter == null)
            {
                // Если Encounter нет, можно изменять
                return true;
            }

            // Проверяем наличие подписанных документов
            var hasSignedDocuments = encounter.Documents
                .Any(d => !d.IsDeleted && d.IsSigned);

            return !hasSignedDocuments;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error checking if Appointment {AppointmentId} can be modified",
                appointmentId);
            return false;
        }
    }
}

