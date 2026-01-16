using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для выполнения миграций в фоне после запуска API
/// Это ускоряет запуск приложения, так как миграции не блокируют старт
/// </summary>
public class MigrationHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MigrationHostedService> _logger;

    public MigrationHostedService(
        IServiceProvider serviceProvider,
        ILogger<MigrationHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Ждем 5 секунд после запуска API, чтобы основные сервисы успели запуститься
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        if (stoppingToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            _logger.LogInformation("Starting database migrations check in background...");

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();

            // Проверяем наличие ожидающих миграций
            var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(stoppingToken);

            if (pendingMigrations.Any())
            {
                _logger.LogInformation(
                    "Found {Count} pending migrations. Applying migrations in background...",
                    pendingMigrations.Count());

                foreach (var migration in pendingMigrations)
                {
                    _logger.LogDebug("Applying migration: {Migration}", migration);
                }

                // Применяем миграции
                await dbContext.Database.MigrateAsync(stoppingToken);

                _logger.LogInformation("Database migrations applied successfully in background");
            }
            else
            {
                _logger.LogInformation("No pending migrations found. Database is up to date.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying database migrations in background");
            // Не пробрасываем исключение, чтобы не останавливать приложение
            // Миграции можно применить вручную позже
        }
    }
}


