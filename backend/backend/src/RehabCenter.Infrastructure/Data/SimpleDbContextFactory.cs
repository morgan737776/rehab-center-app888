using Microsoft.EntityFrameworkCore;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Простая реализация IDbContextFactory для использования в singleton сервисах
/// </summary>
public class SimpleDbContextFactory : IDbContextFactory<RehabCenterDbContext>
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;

    public SimpleDbContextFactory(DbContextOptions<RehabCenterDbContext> options)
    {
        _options = options;
    }

    public RehabCenterDbContext CreateDbContext()
    {
        return new RehabCenterDbContext(_options);
    }
}

