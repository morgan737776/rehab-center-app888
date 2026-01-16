using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для управления социальными заявками (Smart Rehab Core v4.0)
/// </summary>
public class SocialRequestService : ISocialRequestService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<SocialRequestService> _logger;

    public SocialRequestService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<SocialRequestService> logger)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<SocialRequestDto> CreateRequestAsync(CreateSocialRequestDto dto, Guid userId)
    {
        // Проверяем существование пациента
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == dto.PatientId && !p.IsDeleted);

        if (patient == null)
            throw new KeyNotFoundException($"Пациент {dto.PatientId} не найден");

        // Проверяем существование врача
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == userId && !s.IsDeleted);

        if (staff == null)
            throw new KeyNotFoundException($"Сотрудник {userId} не найден");

        // Проверяем RehabGoal, если указан
        if (dto.RehabGoalId.HasValue)
        {
            var goal = await _context.RehabGoals
                .FirstOrDefaultAsync(g => g.Id == dto.RehabGoalId.Value && !g.IsDeleted);

            if (goal == null)
                throw new KeyNotFoundException($"Цель реабилитации {dto.RehabGoalId.Value} не найдена");
        }

        // Проверяем Encounter, если указан
        if (dto.EncounterId.HasValue)
        {
            var encounter = await _context.Encounters
                .FirstOrDefaultAsync(e => e.Id == dto.EncounterId.Value && !e.IsDeleted);

            if (encounter == null)
                throw new KeyNotFoundException($"Случай обслуживания {dto.EncounterId.Value} не найден");
        }

        // Создаем заявку
        var request = _mapper.Map<SocialRequest>(dto);
        request.CreatedByStaffId = userId;
        request.Status = RequestStatus.Draft;
        request.CreatedAt = DateTime.UtcNow;

        await _context.SocialRequests.AddAsync(request);
        await _context.SaveChangesAsync();

        _logger.LogInformation("SocialRequest {RequestId} created for Patient {PatientId} by User {UserId}",
            request.Id, dto.PatientId, userId);

        return await GetRequestAsync(request.Id);
    }

    public async Task<SocialRequestDto> GetRequestAsync(Guid requestId)
    {
        var request = await _context.SocialRequests
            .Include(r => r.Patient)
            .Include(r => r.CreatedByStaff)
            .Include(r => r.ApprovedByStaff)
            .Include(r => r.RehabGoal)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId && !r.IsDeleted);

        if (request == null)
            throw new KeyNotFoundException($"Социальная заявка {requestId} не найдена");

        return MapToDto(request);
    }

    public async Task<List<SocialRequestDto>> GetRequestsByPatientAsync(Guid patientId)
    {
        var requests = await _context.SocialRequests
            .Include(r => r.Patient)
            .Include(r => r.CreatedByStaff)
            .Include(r => r.ApprovedByStaff)
            .AsNoTracking()
            .Where(r => r.PatientId == patientId && !r.IsDeleted)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return requests.Select(MapToDto).ToList();
    }

    public async Task<SocialRequestDto> UpdateRequestAsync(Guid requestId, UpdateSocialRequestDto dto)
    {
        var request = await _context.SocialRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && !r.IsDeleted);

        if (request == null)
            throw new KeyNotFoundException($"Социальная заявка {requestId} не найдена");

        // Обновляем поля
        if (dto.RequestType.HasValue)
            request.RequestType = dto.RequestType.Value;
        if (dto.Priority.HasValue)
            request.Priority = dto.Priority.Value;
        if (dto.Status.HasValue)
            request.Status = dto.Status.Value;
        if (dto.Description != null)
            request.Description = dto.Description;
        if (dto.Justification != null)
            request.Justification = dto.Justification;
        if (dto.Notes != null)
            request.Notes = dto.Notes;

        request.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("SocialRequest {RequestId} updated", requestId);

        return await GetRequestAsync(requestId);
    }

    public async Task<SocialRequestDto> SubmitRequestAsync(Guid requestId, Guid userId)
    {
        var request = await _context.SocialRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && !r.IsDeleted);

        if (request == null)
            throw new KeyNotFoundException($"Социальная заявка {requestId} не найдена");

        if (request.Status != RequestStatus.Draft)
            throw new InvalidOperationException($"Заявка уже отправлена. Текущий статус: {request.Status}");

        request.Status = RequestStatus.Submitted;
        request.SubmittedAt = DateTime.UtcNow;
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("SocialRequest {RequestId} submitted by User {UserId}", requestId, userId);

        return await GetRequestAsync(requestId);
    }

    public async Task<SocialRequestDto> ApproveRequestAsync(Guid requestId, Guid userId)
    {
        var request = await _context.SocialRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && !r.IsDeleted);

        if (request == null)
            throw new KeyNotFoundException($"Социальная заявка {requestId} не найдена");

        if (request.Status != RequestStatus.Submitted)
            throw new InvalidOperationException($"Заявка должна быть в статусе Submitted. Текущий статус: {request.Status}");

        request.Status = RequestStatus.Approved;
        request.ApprovedAt = DateTime.UtcNow;
        request.ApprovedByStaffId = userId;
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("SocialRequest {RequestId} approved by User {UserId}", requestId, userId);

        return await GetRequestAsync(requestId);
    }

    public async Task<SocialRequestDto> RejectRequestAsync(Guid requestId, Guid userId, string? reason = null)
    {
        var request = await _context.SocialRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && !r.IsDeleted);

        if (request == null)
            throw new KeyNotFoundException($"Социальная заявка {requestId} не найдена");

        if (request.Status == RequestStatus.Approved || request.Status == RequestStatus.Completed)
            throw new InvalidOperationException($"Нельзя отклонить заявку в статусе {request.Status}");

        request.Status = RequestStatus.Rejected;
        if (!string.IsNullOrEmpty(reason))
            request.Notes = $"Отклонена: {reason}";
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("SocialRequest {RequestId} rejected by User {UserId}. Reason: {Reason}",
            requestId, userId, reason ?? "Не указана");

        return await GetRequestAsync(requestId);
    }

    private SocialRequestDto MapToDto(SocialRequest request)
    {
        var dto = _mapper.Map<SocialRequestDto>(request);
        return dto;
    }
}

