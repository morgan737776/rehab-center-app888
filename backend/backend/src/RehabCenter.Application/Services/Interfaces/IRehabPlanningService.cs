using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для планирования реабилитации
/// </summary>
public interface IRehabPlanningService
{
    /// <summary>
    /// Создать план реабилитации
    /// </summary>
    Task<RehabPlanDto> CreatePlanAsync(CreateRehabPlanDto dto, Guid userId);
    
    /// <summary>
    /// Получить план по ID
    /// </summary>
    Task<RehabPlanDto> GetPlanAsync(Guid planId);
    
    /// <summary>
    /// Получить план по ID курса реабилитации
    /// </summary>
    Task<RehabPlanDto?> GetPlanByCourseIdAsync(Guid courseId);
    
    /// <summary>
    /// Получить все планы пациента
    /// </summary>
    Task<List<RehabPlanDto>> GetPlansByPatientAsync(Guid patientId);
    
    /// <summary>
    /// Обновить план
    /// </summary>
    Task<RehabPlanDto> UpdatePlanAsync(Guid planId, UpdateRehabPlanDto dto);
    
    /// <summary>
    /// Добавить цель в план
    /// </summary>
    Task<RehabGoalDto> AddGoalAsync(Guid planId, CreateRehabGoalDto dto, Guid userId);
    
    /// <summary>
    /// Обновить цель
    /// </summary>
    Task<RehabGoalDto> UpdateGoalAsync(Guid goalId, UpdateRehabGoalDto dto);
    
    /// <summary>
    /// Удалить цель
    /// </summary>
    Task DeleteGoalAsync(Guid goalId);
    
    /// <summary>
    /// Закрыть план с расчетом эффективности
    /// </summary>
    Task<RehabPlanDto> ClosePlanAsync(Guid planId, Guid userId);
}



