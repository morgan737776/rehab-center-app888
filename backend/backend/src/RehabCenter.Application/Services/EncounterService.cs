using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using DotNetCore.CAP;
using RehabCenter.Application.Events;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы со случаями обслуживания (Encounter)
/// </summary>
public class EncounterService : IEncounterService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<EncounterService> _logger;
    private readonly IAuditService _auditService;
    private readonly ICapPublisher? _capPublisher;

    public EncounterService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<EncounterService> logger,
        IAuditService auditService,
        ICapPublisher? capPublisher = null)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
        _capPublisher = capPublisher;
    }

    public async Task<EncounterDto> CreateAsync(CreateEncounterDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        // Валидация: проверяем существование пациента
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == dto.PatientId && !p.IsDeleted, cancellationToken);

        if (patient == null)
            throw new InvalidOperationException($"Patient with ID {dto.PatientId} not found");

        // Валидация: проверяем существование врача, если указан
        if (dto.StaffId.HasValue)
        {
            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.Id == dto.StaffId.Value && !s.IsDeleted, cancellationToken);

            if (staff == null)
                throw new InvalidOperationException($"Staff with ID {dto.StaffId.Value} not found");
        }

        // Валидация: проверяем Appointment, если указан
        if (dto.AppointmentId.HasValue)
        {
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == dto.AppointmentId.Value && !a.IsDeleted, cancellationToken);

            if (appointment == null)
                throw new InvalidOperationException($"Appointment with ID {dto.AppointmentId.Value} not found");

            // Проверяем, что Appointment не уже связан с другим Encounter
            var existingEncounter = await _context.Encounters
                .FirstOrDefaultAsync(e => e.AppointmentId == dto.AppointmentId.Value && !e.IsDeleted, cancellationToken);

            if (existingEncounter != null)
                throw new InvalidOperationException($"Appointment with ID {dto.AppointmentId.Value} already has an associated Encounter");
        }

        // Валидация: проверяем BedOccupancy, если указан
        if (dto.BedOccupancyId.HasValue)
        {
            var bedOccupancy = await _context.BedOccupancies
                .FirstOrDefaultAsync(bo => bo.Id == dto.BedOccupancyId.Value && !bo.IsDeleted, cancellationToken);

            if (bedOccupancy == null)
                throw new InvalidOperationException($"BedOccupancy with ID {dto.BedOccupancyId.Value} not found");

            // Проверяем, что BedOccupancy не уже связан с другим Encounter
            var existingEncounter = await _context.Encounters
                .FirstOrDefaultAsync(e => e.BedOccupancyId == dto.BedOccupancyId.Value && !e.IsDeleted, cancellationToken);

            if (existingEncounter != null)
                throw new InvalidOperationException($"BedOccupancy with ID {dto.BedOccupancyId.Value} already has an associated Encounter");
        }

        var encounter = new Encounter
        {
            PatientId = dto.PatientId,
            StaffId = dto.StaffId,
            StartTime = dto.StartTime,
            Type = dto.Type,
            Class = dto.Class,
            Status = EncounterStatus.Scheduled,
            AppointmentId = dto.AppointmentId,
            BedOccupancyId = dto.BedOccupancyId,
            ChiefComplaint = dto.ChiefComplaint,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Encounters.AddAsync(encounter, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Encounter {EncounterId} created for Patient {PatientId} by User {UserId}",
            encounter.Id, encounter.PatientId, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Create",
            entityType: nameof(Encounter),
            entityId: encounter.Id.ToString(),
            description: $"Created encounter {encounter.Type} for patient {patient.FullName}",
            changes: new Dictionary<string, object> { ["EncounterId"] = encounter.Id, ["PatientId"] = encounter.PatientId },
            cancellationToken: cancellationToken);

        // Получаем созданный Encounter с навигационными свойствами
        var createdEncounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .FirstOrDefaultAsync(e => e.Id == encounter.Id, cancellationToken);

        return _mapper.Map<EncounterDto>(createdEncounter);
    }

    public async Task<EncounterDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .AsNoTracking()
            .AsSplitQuery() // ✅ ЭТАП 2: Оптимизация N+1
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            return null;

        var dto = _mapper.Map<EncounterDto>(encounter);
        
        // Заполняем вычисляемые поля
        dto.Duration = encounter.EndTime.HasValue 
            ? encounter.EndTime.Value - encounter.StartTime 
            : DateTime.UtcNow - encounter.StartTime;
        dto.IsActive = encounter.Status == EncounterStatus.InProgress;

        return dto;
    }

    public async Task<IEnumerable<EncounterDto>> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var encounters = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .AsNoTracking()
            .AsSplitQuery() // ✅ ЭТАП 2: Оптимизация N+1
            .Where(e => e.PatientId == patientId && !e.IsDeleted)
            .OrderByDescending(e => e.StartTime)
            .ToListAsync(cancellationToken);

        return encounters.Select(e =>
        {
            var dto = _mapper.Map<EncounterDto>(e);
            dto.Duration = e.EndTime.HasValue ? e.EndTime.Value - e.StartTime : DateTime.UtcNow - e.StartTime;
            dto.IsActive = e.Status == EncounterStatus.InProgress;
            return dto;
        });
    }

    public async Task<IEnumerable<EncounterDto>> GetAllAsync(Guid? staffId = null, EncounterStatus? status = null, int? limit = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .AsNoTracking()
            .AsSplitQuery() // ✅ ЭТАП 2: Оптимизация N+1
            .Where(e => !e.IsDeleted);

        if (staffId.HasValue)
            query = query.Where(e => e.StaffId == staffId.Value);

        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);

        query = query.OrderByDescending(e => e.StartTime);

        if (limit.HasValue)
            query = query.Take(limit.Value);

        var encounters = await query.ToListAsync(cancellationToken);

        return encounters.Select(e =>
        {
            var dto = _mapper.Map<EncounterDto>(e);
            dto.Duration = e.EndTime.HasValue ? e.EndTime.Value - e.StartTime : DateTime.UtcNow - e.StartTime;
            dto.IsActive = e.Status == EncounterStatus.InProgress;
            return dto;
        });
    }

    public async Task<IEnumerable<EncounterDto>> GetActiveByStaffIdAsync(Guid staffId, CancellationToken cancellationToken = default)
    {
        var encounters = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .AsNoTracking()
            .Where(e => e.StaffId == staffId 
                && e.Status == EncounterStatus.InProgress 
                && !e.IsDeleted)
            .OrderByDescending(e => e.StartTime)
            .ToListAsync(cancellationToken);

        return encounters.Select(e =>
        {
            var dto = _mapper.Map<EncounterDto>(e);
            dto.Duration = e.EndTime.HasValue ? e.EndTime.Value - e.StartTime : DateTime.UtcNow - e.StartTime;
            dto.IsActive = true;
            return dto;
        });
    }

    public async Task<EncounterDto> UpdateAsync(Guid id, UpdateEncounterDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter with ID {id} not found");

        // Нельзя изменять подписанный Encounter
        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot modify signed Encounter. Create a new one if needed.");

        // Валидация Staff, если указан
        if (dto.StaffId.HasValue)
        {
            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.Id == dto.StaffId.Value && !s.IsDeleted, cancellationToken);

            if (staff == null)
                throw new InvalidOperationException($"Staff with ID {dto.StaffId.Value} not found");
        }

        // Обновляем поля
        if (dto.StaffId.HasValue)
            encounter.StaffId = dto.StaffId.Value;

        if (dto.EndTime.HasValue)
            encounter.EndTime = dto.EndTime.Value;

        if (dto.Status.HasValue)
        {
            // Валидация перехода статусов
            if (!IsValidStatusTransition(encounter.Status, dto.Status.Value))
                throw new InvalidOperationException($"Invalid status transition from {encounter.Status} to {dto.Status.Value}");

            encounter.Status = dto.Status.Value;
        }

        if (dto.ChiefComplaint != null)
            encounter.ChiefComplaint = dto.ChiefComplaint;

        encounter.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Encounter {EncounterId} updated by User {UserId}",
            encounter.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Update",
            entityType: nameof(Encounter),
            entityId: encounter.Id.ToString(),
            description: $"Updated encounter: Status={dto.Status}, EndTime={dto.EndTime}",
            changes: new Dictionary<string, object> { ["Status"] = dto.Status?.ToString() ?? "", ["EndTime"] = dto.EndTime?.ToString() ?? "" },
            cancellationToken: cancellationToken);

        // Получаем обновленный Encounter
        var updatedEncounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .FirstOrDefaultAsync(e => e.Id == encounter.Id, cancellationToken);

        var result = _mapper.Map<EncounterDto>(updatedEncounter);
        result.Duration = updatedEncounter!.EndTime.HasValue 
            ? updatedEncounter.EndTime.Value - updatedEncounter.StartTime 
            : DateTime.UtcNow - updatedEncounter.StartTime;
        result.IsActive = updatedEncounter.Status == EncounterStatus.InProgress;

        return result;
    }

    public async Task<EncounterDto> StartAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter with ID {id} not found");

        if (encounter.Status != EncounterStatus.Scheduled)
            throw new InvalidOperationException($"Cannot start Encounter with status {encounter.Status}. Only Scheduled encounters can be started.");

        encounter.Status = EncounterStatus.InProgress;
        encounter.StartTime = DateTime.UtcNow; // Обновляем время начала на фактическое
        encounter.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Encounter {EncounterId} started by User {UserId}",
            encounter.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Start",
            entityType: nameof(Encounter),
            entityId: encounter.Id.ToString(),
            description: "Encounter started",
            cancellationToken: cancellationToken);

        var updatedEncounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .FirstOrDefaultAsync(e => e.Id == encounter.Id, cancellationToken);

        var result = _mapper.Map<EncounterDto>(updatedEncounter!);
        result.IsActive = true;
        result.Duration = DateTime.UtcNow - updatedEncounter!.StartTime;

        return result;
    }

    public async Task<EncounterDto> CompleteAsync(Guid id, DateTime? endTime, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter with ID {id} not found");

        if (encounter.Status != EncounterStatus.InProgress)
            throw new InvalidOperationException($"Cannot complete Encounter with status {encounter.Status}. Only InProgress encounters can be completed.");

        encounter.Status = EncounterStatus.Completed;
        encounter.EndTime = endTime ?? DateTime.UtcNow;
        encounter.UpdatedAt = DateTime.UtcNow;

        // ⭐ БИЗНЕС-ЛОГИКА: Автоматическое закрытие связанного Appointment
        if (encounter.AppointmentId.HasValue)
        {
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == encounter.AppointmentId.Value && !a.IsDeleted, cancellationToken);

            if (appointment != null && appointment.Status != AppointmentStatus.Completed)
            {
                appointment.Status = AppointmentStatus.Completed;
                appointment.ActualEndTime = encounter.EndTime;
                appointment.UpdatedAt = DateTime.UtcNow;

                _logger.LogInformation(
                    "Auto-completed Appointment {AppointmentId} when Encounter {EncounterId} was completed",
                    appointment.Id, encounter.Id);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Encounter {EncounterId} completed by User {UserId}",
            encounter.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Complete",
            entityType: nameof(Encounter),
            entityId: encounter.Id.ToString(),
            description: $"Encounter completed. EndTime={encounter.EndTime}",
            cancellationToken: cancellationToken);

        // Публикуем событие через CAP (Outbox Pattern)
        if (_capPublisher != null)
        {
            var updatedEncounterForEvent = await _context.Encounters
                .Include(e => e.Patient)
                .Include(e => e.Staff)
                .Include(e => e.Orders)
                    .ThenInclude(o => o.Service)
                .Include(e => e.Documents)
                .AsSplitQuery() // ✅ ЭТАП 2: Оптимизация N+1 - глубокие ThenInclude
                .FirstOrDefaultAsync(e => e.Id == encounter.Id, cancellationToken);

            if (updatedEncounterForEvent != null)
            {
                // Собираем информацию об услугах для биллинга
                var services = updatedEncounterForEvent.Orders
                    .Where(o => o.ServiceId.HasValue && !o.IsDeleted)
                    .Select(o => new EncounterCompletedService
                    {
                        ServiceId = o.ServiceId!.Value,
                        ServiceName = o.Service?.Name ?? string.Empty,
                        Price = o.Service?.Price ?? 0,
                        Quantity = 1,
                        ServiceDate = o.StartDate
                    })
                    .ToList();

                var encounterCompletedEvent = new EncounterCompletedEvent
                {
                    EncounterId = updatedEncounterForEvent.Id,
                    PatientId = updatedEncounterForEvent.PatientId,
                    StaffId = updatedEncounterForEvent.StaffId ?? Guid.Empty,
                    StaffName = updatedEncounterForEvent.Staff?.FullName ?? string.Empty,
                    StartTime = updatedEncounterForEvent.StartTime,
                    EndTime = updatedEncounterForEvent.EndTime!.Value,
                    EncounterType = updatedEncounterForEvent.Type,
                    TotalCost = services.Sum(s => s.Price * s.Quantity),
                    Services = services,
                    CompletedAt = DateTime.UtcNow,
                    CompletedByUserId = currentUserId
                };

                // Публикуем событие через CAP (Outbox Pattern)
                await _capPublisher.PublishAsync("encounter.completed", encounterCompletedEvent, cancellationToken: cancellationToken);

                _logger.LogInformation(
                    "Published encounter.completed event for EncounterId: {EncounterId} via CAP Outbox",
                    updatedEncounterForEvent.Id);
            }
        }

        var updatedEncounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .FirstOrDefaultAsync(e => e.Id == encounter.Id, cancellationToken);

        var result = _mapper.Map<EncounterDto>(updatedEncounter!);
        result.Duration = updatedEncounter!.EndTime!.Value - updatedEncounter.StartTime;
        result.IsActive = false;

        return result;
    }

    public async Task<EncounterDto> SignAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .Include(e => e.Documents)
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter with ID {id} not found");

        if (encounter.Status != EncounterStatus.Completed)
            throw new InvalidOperationException($"Cannot sign Encounter with status {encounter.Status}. Only Completed encounters can be signed.");

        // Проверяем, что все документы подписаны
        var unsignedDocuments = encounter.Documents
            .Where(d => !d.IsDeleted && !d.IsSigned)
            .ToList();

        if (unsignedDocuments.Any())
            throw new InvalidOperationException($"Cannot sign Encounter. {unsignedDocuments.Count} document(s) are not signed.");

        encounter.Status = EncounterStatus.Signed;
        encounter.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Encounter {EncounterId} signed by User {UserId}",
            encounter.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Sign",
            entityType: nameof(Encounter),
            entityId: encounter.Id.ToString(),
            description: "Encounter signed",
            cancellationToken: cancellationToken);

        var updatedEncounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .FirstOrDefaultAsync(e => e.Id == encounter.Id, cancellationToken);

        var result = _mapper.Map<EncounterDto>(updatedEncounter!);
        result.Duration = updatedEncounter!.EndTime!.Value - updatedEncounter.StartTime;
        result.IsActive = false;

        return result;
    }

    public async Task<bool> CancelAsync(Guid id, string reason, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter with ID {id} not found");

        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot cancel signed Encounter.");

        encounter.Status = EncounterStatus.Cancelled;
        encounter.EndTime = DateTime.UtcNow;
        encounter.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Encounter {EncounterId} cancelled by User {UserId}. Reason: {Reason}",
            encounter.Id, currentUserId, reason);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Cancel",
            entityType: nameof(Encounter),
            entityId: encounter.Id.ToString(),
            description: $"Encounter cancelled. Reason: {reason}",
            cancellationToken: cancellationToken);

        return true;
    }

    /// <summary>
    /// Проверка валидности перехода статусов
    /// </summary>
    private static bool IsValidStatusTransition(EncounterStatus current, EncounterStatus next)
    {
        return current switch
        {
            EncounterStatus.Scheduled => next == EncounterStatus.InProgress || next == EncounterStatus.Cancelled,
            EncounterStatus.InProgress => next == EncounterStatus.Completed || next == EncounterStatus.Cancelled,
            EncounterStatus.Completed => next == EncounterStatus.Signed,
            EncounterStatus.Signed => false, // Нельзя изменить подписанный
            EncounterStatus.Cancelled => false, // Нельзя изменить отмененный
            _ => false
        };
    }
}

