using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для проверки взаимодействий лекарств
/// </summary>
public interface IDrugInteractionService
{
    /// <summary>
    /// Проверить взаимодействия при назначении лекарства
    /// </summary>
    Task<DrugInteractionCheckResultDto> CheckInteractionsAsync(
        Guid drugId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить взаимодействия между списком лекарств
    /// </summary>
    Task<DrugInteractionCheckResultDto> CheckMultipleDrugsInteractionsAsync(
        List<Guid> drugIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить рекомендации по назначению с учетом взаимодействий
    /// </summary>
    Task<MedicationRecommendationDto> GetMedicationRecommendationAsync(
        Guid drugId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить взаимодействия для нового назначения
    /// </summary>
    Task<List<DrugInteractionDto>> CheckInteractionsForNewOrderAsync(
        Guid drugId,
        Guid encounterId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все известные взаимодействия для лекарства
    /// </summary>
    Task<List<DrugInteractionDto>> GetDrugInteractionsAsync(
        Guid drugId,
        CancellationToken cancellationToken = default);
}
