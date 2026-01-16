using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с клиническими наблюдениями
/// ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
/// </summary>
public class ClinicalObservationService : IClinicalObservationService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ClinicalObservationService> _logger;
    private readonly IAuditService _auditService;

    public ClinicalObservationService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<ClinicalObservationService> logger,
        IAuditService auditService)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<ClinicalObservationDto> CreateAsync(
        CreateClinicalObservationDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        // Проверяем существование Encounter
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == dto.EncounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter with ID {dto.EncounterId} not found");

        // Проверяем существование Staff
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == currentUserId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new KeyNotFoundException($"Staff with ID {currentUserId} not found");

        var observation = new ClinicalObservation
        {
            EncounterId = dto.EncounterId,
            Category = dto.Category,
            Code = dto.Code,
            DisplayName = dto.DisplayName,
            Value = dto.Value,
            EffectiveDateTime = dto.EffectiveDateTime,
            PerformerId = currentUserId,
            Status = dto.Status,
            Interpretation = dto.Interpretation,
            ReferenceRange = dto.ReferenceRange,
            Metadata = dto.Metadata,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        _context.ClinicalObservations.Add(observation);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ClinicalObservation {ObservationId} created for Encounter {EncounterId} by User {UserId}",
            observation.Id, dto.EncounterId, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Create",
            entityType: nameof(ClinicalObservation),
            entityId: observation.Id.ToString(),
            description: $"Created observation: {dto.Code}",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(observation.Id, cancellationToken) ?? throw new InvalidOperationException("Failed to retrieve created observation");
    }

    public async Task<ClinicalObservationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var observation = await _context.ClinicalObservations
            .Include(o => o.Encounter)
            .Include(o => o.Staff)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, cancellationToken);

        if (observation == null)
            return null;

        return _mapper.Map<ClinicalObservationDto>(observation);
    }

    public async Task<List<ClinicalObservationDto>> GetByPatientIdAsync(
        Guid patientId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? observationType = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ClinicalObservations
            .Include(o => o.Encounter)
                .ThenInclude(e => e.Patient)
            .Include(o => o.Staff)
            .AsNoTracking() // ⚡ Performance: No tracking for read-only queries
            .AsSplitQuery() // ⚡ Performance: Split query to avoid cartesian explosion with multiple collections
            .Where(o => !o.IsDeleted && o.Encounter.PatientId == patientId);

        if (startDate.HasValue)
            query = query.Where(o => o.EffectiveDateTime >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.EffectiveDateTime <= endDate.Value);

        if (!string.IsNullOrEmpty(observationType))
            query = query.Where(o => o.Category == observationType || o.Code == observationType);

        var observations = await query
            .OrderByDescending(o => o.EffectiveDateTime)
            .ToListAsync(cancellationToken);

        return observations.Select(o => _mapper.Map<ClinicalObservationDto>(o)).ToList();
    }
}

