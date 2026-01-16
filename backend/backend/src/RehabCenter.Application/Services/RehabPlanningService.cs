using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для планирования реабилитации (Smart Rehab Core v4.0)
/// </summary>
public class RehabPlanningService : IRehabPlanningService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<RehabPlanningService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IRehabLoadValidationService? _loadValidationService;

    public RehabPlanningService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<RehabPlanningService> logger,
        IServiceProvider serviceProvider,
        IRehabLoadValidationService? loadValidationService = null)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _serviceProvider = serviceProvider;
        _loadValidationService = loadValidationService;
    }

    public async Task<RehabPlanDto> CreatePlanAsync(CreateRehabPlanDto dto, Guid userId)
    {
        // Проверяем существование курса реабилитации
        var course = await _context.RehabilitationCourses
            .Include(c => c.Patient)
            .FirstOrDefaultAsync(c => c.Id == dto.RehabilitationCourseId && !c.IsDeleted);

        if (course == null)
            throw new KeyNotFoundException($"Курс реабилитации {dto.RehabilitationCourseId} не найден");

        // Проверяем, что план еще не создан для этого курса
        var existingPlan = await _context.RehabPlans
            .FirstOrDefaultAsync(p => p.RehabilitationCourseId == dto.RehabilitationCourseId && !p.IsDeleted);

        if (existingPlan != null)
            throw new InvalidOperationException($"План реабилитации уже существует для курса {dto.RehabilitationCourseId}");

        // Проверяем существование врача
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == userId && !s.IsDeleted);

        if (staff == null)
            throw new KeyNotFoundException($"Сотрудник {userId} не найден");

        // Проверяем Encounter, если указан
        if (dto.EncounterId.HasValue)
        {
            var encounter = await _context.Encounters
                .FirstOrDefaultAsync(e => e.Id == dto.EncounterId.Value && !e.IsDeleted);

            if (encounter == null)
                throw new KeyNotFoundException($"Случай обслуживания {dto.EncounterId.Value} не найден");
        }

        // Создаем план
        var plan = _mapper.Map<RehabPlan>(dto);
        plan.CreatedByStaffId = userId;
        plan.Status = RehabPlanStatus.Active;
        plan.CreatedAt = DateTime.UtcNow;

        // Синхронизируем даты с курсом, если не указаны
        if (plan.StartDate == default)
            plan.StartDate = course.StartDate;
        if (plan.PlannedEndDate == null && course.PlannedEndDate != null)
            plan.PlannedEndDate = course.PlannedEndDate;

        await _context.RehabPlans.AddAsync(plan);
        await _context.SaveChangesAsync();

        _logger.LogInformation("RehabPlan {PlanId} created for Course {CourseId} by User {UserId}",
            plan.Id, dto.RehabilitationCourseId, userId);

        return await GetPlanAsync(plan.Id);
    }

    public async Task<RehabPlanDto> GetPlanAsync(Guid planId)
    {
        var plan = await _context.RehabPlans
            .Include(p => p.RehabilitationCourse)
            .Include(p => p.CreatedByStaff)
            .Include(p => p.Goals)
                .ThenInclude(g => g.ICFCode)
            .Include(p => p.Goals)
                .ThenInclude(g => g.ProgressMetric)
            .Include(p => p.Goals)
                .ThenInclude(g => g.SocialRequest)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId && !p.IsDeleted);

        if (plan == null)
            throw new KeyNotFoundException($"План реабилитации {planId} не найден");

        return MapToDto(plan);
    }

    public async Task<RehabPlanDto?> GetPlanByCourseIdAsync(Guid courseId)
    {
        var plan = await _context.RehabPlans
            .Include(p => p.RehabilitationCourse)
            .Include(p => p.CreatedByStaff)
            .Include(p => p.Goals)
                .ThenInclude(g => g.ICFCode)
            .Include(p => p.Goals)
                .ThenInclude(g => g.ProgressMetric)
            .Include(p => p.Goals)
                .ThenInclude(g => g.SocialRequest)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.RehabilitationCourseId == courseId && !p.IsDeleted);

        return plan != null ? MapToDto(plan) : null;
    }

    public async Task<List<RehabPlanDto>> GetPlansByPatientAsync(Guid patientId)
    {
        var plans = await _context.RehabPlans
            .Include(p => p.RehabilitationCourse)
                .ThenInclude(c => c.Patient)
            .Include(p => p.CreatedByStaff)
            .Include(p => p.Goals)
                .ThenInclude(g => g.ICFCode)
            .AsNoTracking()
            .Where(p => p.RehabilitationCourse.PatientId == patientId && !p.IsDeleted)
            .OrderByDescending(p => p.StartDate)
            .ToListAsync();

        return plans.Select(MapToDto).ToList();
    }

    public async Task<RehabPlanDto> UpdatePlanAsync(Guid planId, UpdateRehabPlanDto dto)
    {
        var plan = await _context.RehabPlans
            .Include(p => p.RehabilitationCourse)
            .FirstOrDefaultAsync(p => p.Id == planId && !p.IsDeleted);

        if (plan == null)
            throw new KeyNotFoundException($"План реабилитации {planId} не найден");

        // Обновляем поля
        if (dto.StartDate.HasValue)
            plan.StartDate = dto.StartDate.Value;
        if (dto.PlannedEndDate.HasValue)
            plan.PlannedEndDate = dto.PlannedEndDate;
        if (dto.EndDate.HasValue)
            plan.EndDate = dto.EndDate;
        if (dto.Status.HasValue)
        {
            plan.Status = dto.Status.Value;
            // Синхронизируем статус с курсом
            await SyncStatusWithCourseAsync(plan);
        }
        if (dto.Prognosis != null)
            plan.Prognosis = dto.Prognosis;

        plan.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("RehabPlan {PlanId} updated", planId);

        return await GetPlanAsync(planId);
    }

    public async Task<RehabGoalDto> AddGoalAsync(Guid planId, CreateRehabGoalDto dto, Guid userId)
    {
        // Проверяем существование плана
        var plan = await _context.RehabPlans
            .Include(p => p.RehabilitationCourse)
                .ThenInclude(c => c.Patient)
            .FirstOrDefaultAsync(p => p.Id == planId && !p.IsDeleted);

        if (plan == null)
            throw new KeyNotFoundException($"План реабилитации {planId} не найден");

        // Проверяем существование МКФ кода
        var icfCode = await _context.ICFCodes
            .FirstOrDefaultAsync(c => c.Id == dto.ICFCodeId && !c.IsDeleted && c.IsActive);

        if (icfCode == null)
            throw new KeyNotFoundException($"МКФ код {dto.ICFCodeId} не найден или неактивен");

        // Создаем цель
        var goal = _mapper.Map<RehabGoal>(dto);
        goal.RehabPlanId = planId;
        goal.CreatedAt = DateTime.UtcNow;

        await _context.RehabGoals.AddAsync(goal);
        await _context.SaveChangesAsync();

        _logger.LogInformation("RehabGoal {GoalId} added to Plan {PlanId} with ICF Code {ICFCode}",
            goal.Id, planId, icfCode.Code);

        // ⭐ SMART REHAB CORE v4.0: Автоматическое создание SocialRequest для МКФ категории "e"
        if (icfCode.Category == "e" && dto.InitialValue < 2 && dto.TargetValue > dto.InitialValue)
        {
            try
            {
                // Используем IServiceProvider для избежания циклической зависимости
                using var scope = _serviceProvider.CreateScope();
                var socialRequestService = scope.ServiceProvider.GetRequiredService<ISocialRequestService>();

                var socialRequestDto = new CreateSocialRequestDto
                {
                    PatientId = plan.RehabilitationCourse.PatientId,
                    RehabGoalId = goal.Id,
                    EncounterId = plan.EncounterId,
                    RequestType = DetermineRequestTypeFromIcfCode(icfCode.Code),
                    Priority = RequestPriority.Medium,
                    Justification = $"Автоматически создана на основе цели реабилитации: {icfCode.Description}",
                    Description = $"Цель: улучшить {icfCode.Description} с {dto.InitialValue} до {dto.TargetValue} баллов"
                };

                var socialRequest = await socialRequestService.CreateRequestAsync(socialRequestDto, userId);
                goal.SocialRequestId = socialRequest.Id;
                await _context.SaveChangesAsync();

                _logger.LogInformation("SocialRequest {RequestId} auto-created for Goal {GoalId} with ICF Code {ICFCode}",
                    socialRequest.Id, goal.Id, icfCode.Code);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to auto-create SocialRequest for Goal {GoalId}", goal.Id);
                // Не прерываем выполнение, только логируем ошибку
            }
        }

        return await GetGoalAsync(goal.Id);
    }

    public async Task<RehabGoalDto> UpdateGoalAsync(Guid goalId, UpdateRehabGoalDto dto)
    {
        var goal = await _context.RehabGoals
            .Include(g => g.ICFCode)
            .FirstOrDefaultAsync(g => g.Id == goalId && !g.IsDeleted);

        if (goal == null)
            throw new KeyNotFoundException($"Цель реабилитации {goalId} не найдена");

        // Обновляем поля
        if (dto.CurrentValue.HasValue)
        {
            goal.CurrentValue = dto.CurrentValue.Value;
            // Проверяем, достигнута ли цель
            if (goal.CurrentValue >= goal.TargetValue && !goal.IsAchieved)
            {
                goal.IsAchieved = true;
                goal.AchievedDate = DateTime.UtcNow;
            }
            else if (goal.CurrentValue < goal.TargetValue && goal.IsAchieved)
            {
                goal.IsAchieved = false;
                goal.AchievedDate = null;
            }
        }
        if (dto.Deadline.HasValue)
            goal.Deadline = dto.Deadline;
        if (dto.Description != null)
            goal.Description = dto.Description;
        if (dto.IsAchieved.HasValue)
        {
            goal.IsAchieved = dto.IsAchieved.Value;
            goal.AchievedDate = dto.IsAchieved.Value ? DateTime.UtcNow : null;
        }
        if (dto.ProgressMetricId.HasValue)
            goal.ProgressMetricId = dto.ProgressMetricId;

        goal.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("RehabGoal {GoalId} updated", goalId);

        return await GetGoalAsync(goalId);
    }

    public async Task DeleteGoalAsync(Guid goalId)
    {
        var goal = await _context.RehabGoals
            .FirstOrDefaultAsync(g => g.Id == goalId && !g.IsDeleted);

        if (goal == null)
            throw new KeyNotFoundException($"Цель реабилитации {goalId} не найдена");

        // Soft delete
        goal.IsDeleted = true;
        goal.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("RehabGoal {GoalId} deleted", goalId);
    }

    public async Task<RehabPlanDto> ClosePlanAsync(Guid planId, Guid userId)
    {
        var plan = await _context.RehabPlans
            .Include(p => p.Goals)
            .Include(p => p.RehabilitationCourse)
            .FirstOrDefaultAsync(p => p.Id == planId && !p.IsDeleted);

        if (plan == null)
            throw new KeyNotFoundException($"План реабилитации {planId} не найден");

        // Рассчитываем эффективность
        var totalGoals = plan.Goals.Count(g => !g.IsDeleted && g.CurrentValue.HasValue);
        var achievedGoals = plan.Goals.Count(g => !g.IsDeleted && g.CurrentValue.HasValue && g.IsAchieved);

        if (totalGoals > 0)
        {
            plan.EffectivenessPercentage = (decimal)achievedGoals / totalGoals * 100;
        }

        plan.Status = RehabPlanStatus.Completed;
        plan.EndDate = DateTime.UtcNow;
        plan.UpdatedAt = DateTime.UtcNow;

        // Синхронизируем статус с курсом
        await SyncStatusWithCourseAsync(plan);

        await _context.SaveChangesAsync();

        _logger.LogInformation("RehabPlan {PlanId} closed with effectiveness {Effectiveness}%",
            planId, plan.EffectivenessPercentage);

        return await GetPlanAsync(planId);
    }

    // Приватные методы

    private async Task<RehabGoalDto> GetGoalAsync(Guid goalId)
    {
        var goal = await _context.RehabGoals
            .Include(g => g.ICFCode)
            .Include(g => g.ProgressMetric)
            .Include(g => g.SocialRequest)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == goalId && !g.IsDeleted);

        if (goal == null)
            throw new KeyNotFoundException($"Цель реабилитации {goalId} не найдена");

        return _mapper.Map<RehabGoalDto>(goal);
    }

    private RehabPlanDto MapToDto(RehabPlan plan)
    {
        var dto = _mapper.Map<RehabPlanDto>(plan);
        dto.Goals = plan.Goals
            .Where(g => !g.IsDeleted)
            .Select(g => _mapper.Map<RehabGoalDto>(g))
            .ToList();
        return dto;
    }

    private async Task SyncStatusWithCourseAsync(RehabPlan plan)
    {
        var course = plan.RehabilitationCourse;
        if (course == null) return;

        // Синхронизация статусов
        course.Status = plan.Status switch
        {
            RehabPlanStatus.Active => CourseStatus.Active,
            RehabPlanStatus.Completed => CourseStatus.Completed,
            RehabPlanStatus.Cancelled => CourseStatus.Cancelled,
            _ => course.Status
        };

        if (plan.EndDate.HasValue && course.EndDate == null)
            course.EndDate = plan.EndDate;

        await _context.SaveChangesAsync();
    }

    private SocialRequestType DetermineRequestTypeFromIcfCode(string icfCode)
    {
        // Определяем тип заявки на основе кода МКФ
        // e115 - продукты и технологии для личного повседневного использования (может быть коляска)
        // e120 - продукты и технологии для личной мобильности (костыли, коляска)
        // e150 - дизайн, строительство и строительные продукты и технологии зданий (адаптация жилья)
        // e340 - персональные помощники (уход на дому)
        // e355 - медицинские работники (уход на дому)
        
        if (icfCode.StartsWith("e115") || icfCode.StartsWith("e120"))
            return SocialRequestType.Wheelchair;
        if (icfCode.StartsWith("e150"))
            return SocialRequestType.HousingAdaptation;
        if (icfCode.StartsWith("e340") || icfCode.StartsWith("e355"))
            return SocialRequestType.HomeCare;
        if (icfCode.StartsWith("e250"))
            return SocialRequestType.HearingAid; // e250 - звук
        if (icfCode.StartsWith("e240"))
            return SocialRequestType.VisionAid; // e240 - свет
        
        return SocialRequestType.Other;
    }
}

