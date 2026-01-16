using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация read-only контекста БД для работы с read replica
/// </summary>
public class ReadOnlyDbContext : RehabCenter.Application.Services.Interfaces.IReadOnlyDbContext
{
    private readonly RehabCenterDbContext _context;

    public ReadOnlyDbContext(RehabCenterDbContext context)
    {
        _context = context;
    }

    public RehabCenterDbContext GetReadOnlyContext()
    {
        return _context;
    }
}

