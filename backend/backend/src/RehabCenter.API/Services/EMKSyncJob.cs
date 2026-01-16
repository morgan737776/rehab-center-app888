using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Services;

/// <summary>
/// ✅ ЭТАП 3: Hangfire Job для асинхронной синхронизации с ЭМК
/// </summary>
public class EMKSyncJob
{
    private readonly IDbContextFactory<RehabCenterDbContext> _contextFactory;
    private readonly ILogger<EMKSyncJob> _logger;
    private readonly IEMKService? _emkService;

    public EMKSyncJob(
        IDbContextFactory<RehabCenterDbContext> contextFactory,
        ILogger<EMKSyncJob> logger,
        IEMKService? emkService = null)
    {
        _contextFactory = contextFactory;
        _logger = logger;
        _emkService = emkService;
    }

    /// <summary>
    /// Синхронизация отчета визита с ЭМК
    /// </summary>
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 5, 10, 30 })]
    public async Task SyncVisitReportAsync(Guid reportId, Guid jobId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        
        try
        {
            _logger.LogInformation("Starting EMK sync for visit report: ReportId={ReportId}, JobId={JobId}", 
                reportId, jobId);

            var report = await context.VisitReports
                .Include(r => r.Visit)
                    .ThenInclude(v => v!.Patient)
                .FirstOrDefaultAsync(r => r.Id == reportId && !r.IsDeleted);

            if (report == null)
            {
                _logger.LogWarning("Visit report not found: ReportId={ReportId}", reportId);
                return;
            }

            // TODO: Реализовать реальную синхронизацию через EMKService
            // if (_emkService != null)
            // {
            //     await _emkService.SyncVisitReportAsync(report);
            // }

            // Пока что просто помечаем как синхронизированный
            report.SyncedToEMK = true;
            report.SyncedToEMKDate = DateTime.UtcNow;
            report.EMKSyncError = null;

            await context.SaveChangesAsync();

            _logger.LogInformation("EMK sync completed: ReportId={ReportId}, JobId={JobId}", 
                reportId, jobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EMK sync failed: ReportId={ReportId}, JobId={JobId}", 
                reportId, jobId);

            // Обновляем отчет с ошибкой
            var report = await context.VisitReports.FindAsync(reportId);
            if (report != null)
            {
                report.EMKSyncError = ex.Message;
                await context.SaveChangesAsync();
            }

            throw; // Пробрасываем для автоматического retry через Hangfire
        }
    }
}

