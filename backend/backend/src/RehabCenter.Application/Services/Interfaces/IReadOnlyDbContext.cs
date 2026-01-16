using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс для read-only контекста БД (read replica)
/// Используется для разделения read/write операций
/// </summary>
public interface IReadOnlyDbContext
{
    RehabCenterDbContext GetReadOnlyContext();
}

