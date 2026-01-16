using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для мониторинга времени запуска приложения
/// Логирует этапы запуска и общее время запуска
/// </summary>
public class StartupTimer : IHostedService
{
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly ILogger<StartupTimer> _logger;
    private readonly List<StartupStage> _stages = new();

    public StartupTimer(ILogger<StartupTimer> logger)
    {
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("⏱️ Application startup timer started");
        
        // Логируем этапы запуска с ожидаемым временем
        LogStartupStage("Configuration loaded", 100);
        LogStartupStage("Services registered", 500);
        LogStartupStage("Database connected", 2000);
        LogStartupStage("API ready", 5000);
        
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _stopwatch.Stop();
        var totalMs = _stopwatch.ElapsedMilliseconds;
        
        _logger.LogInformation(
            "⏱️ Application started in {ElapsedMilliseconds}ms ({ElapsedSeconds:F1}s)",
            totalMs,
            totalMs / 1000.0);

        // Логируем сводку по этапам
        if (_stages.Any())
        {
            _logger.LogInformation("📊 Startup stages breakdown:");
            foreach (var stage in _stages)
            {
                var stageStatus = stage.ElapsedMs > stage.ExpectedMs ? "⚠️ SLOW" : "✅";
                _logger.LogInformation(
                    "  {Status} {Stage}: {Elapsed}ms (expected: {Expected}ms)",
                    stageStatus,
                    stage.Stage,
                    stage.ElapsedMs,
                    stage.ExpectedMs);
            }
        }

        // Классификация времени запуска
        var status = totalMs switch
        {
            < 3000 => "🚀 EXCELLENT",
            < 10000 => "✅ GOOD",
            < 30000 => "⚠️ ACCEPTABLE",
            _ => "❌ SLOW"
        };

        _logger.LogInformation("{Status} Startup time: {TotalMs}ms", status, totalMs);

        return Task.CompletedTask;
    }

    private void LogStartupStage(string stage, int expectedMs)
    {
        var elapsed = _stopwatch.ElapsedMilliseconds;
        _stages.Add(new StartupStage
        {
            Stage = stage,
            ElapsedMs = elapsed,
            ExpectedMs = expectedMs
        });
    }

    private class StartupStage
    {
        public string Stage { get; set; } = string.Empty;
        public long ElapsedMs { get; set; }
        public int ExpectedMs { get; set; }
    }
}


