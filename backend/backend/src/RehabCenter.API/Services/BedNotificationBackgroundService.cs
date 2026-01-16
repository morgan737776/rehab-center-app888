using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RehabCenter.API.Services;

namespace RehabCenter.API.Services;

/// <summary>
/// Фоновый сервис для периодической проверки выписок и критических ситуаций
/// </summary>
public class BedNotificationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BedNotificationBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1); // Проверка каждый час

    public BedNotificationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<BedNotificationBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BedNotificationBackgroundService запущен");

        // Первая проверка через 5 минут после старта
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var notificationService = scope.ServiceProvider.GetRequiredService<BedNotificationService>();

                    // Проверка ближайших выписок
                    await notificationService.CheckUpcomingDischargesAsync();

                    // Проверка критических ситуаций
                    await notificationService.CheckCriticalSituationsAsync();
                }

                _logger.LogInformation("Проверка уведомлений завершена. Следующая проверка через {Interval}", _checkInterval);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при выполнении фоновой проверки уведомлений");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        _logger.LogInformation("BedNotificationBackgroundService остановлен");
    }
}

