using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для проверки клинических правил (Clinical Rules Engine - Lite)
/// Обеспечивает контроль качества документации
/// </summary>
public interface IClinicalRulesService
{
    /// <summary>
    /// Проверить клинические правила для документа перед подписанием
    /// </summary>
    /// <param name="document">Клинический документ</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список предупреждений (если есть нарушения правил)</returns>
    Task<List<ClinicalRuleWarningDto>> ValidateDocumentAsync(ClinicalDocument document, CancellationToken cancellationToken = default);
}

