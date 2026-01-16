using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы со справочником МКФ
/// </summary>
public interface IIcfService
{
    /// <summary>
    /// Поиск кодов МКФ по ключевым словам
    /// Пример: "ходьба" -> d450
    /// </summary>
    Task<List<ICFCode>> SearchCodesAsync(string searchText, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить код МКФ по ID
    /// </summary>
    Task<ICFCode?> GetCodeByIdAsync(Guid codeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить код МКФ по коду (например, "d450")
    /// </summary>
    Task<ICFCode?> GetCodeByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить дерево МКФ (иерархия)
    /// </summary>
    Task<List<ICFCode>> GetTreeAsync(string? category = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все коды МКФ для домена (b, s, d, e)
    /// </summary>
    Task<List<ICFCode>> GetCodesByDomainAsync(string domain, CancellationToken cancellationToken = default);
}

