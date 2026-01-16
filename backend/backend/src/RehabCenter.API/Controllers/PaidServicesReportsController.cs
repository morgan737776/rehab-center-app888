using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.DTOs.Billing;
using RehabCenter.Application.Services;
using RehabCenter.API.Helpers;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для отчетов по платным услугам
/// </summary>
[ApiController]
[Route("api/paid-services-reports")]
[Authorize(Roles = "Admin,HeadOfDepartment,ChiefPhysician,Manager")]
public class PaidServicesReportsController : ControllerBase
{
    private readonly IPaidServicesReportService _reportService;

    public PaidServicesReportsController(IPaidServicesReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Получить отчет по платным услугам
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPaidServicesReport(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] ReportPeriod period = ReportPeriod.Month,
        [FromQuery] List<Guid>? patientIds = null)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var report = await _reportService.GetPaidServicesReportAsync(start, end, period, patientIds);
            return Ok(report);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Получить отчет по платным услугам для конкретного пациента
    /// </summary>
    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetPatientPaidServicesReport(
        Guid patientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = DateTimeHelper.ToUtc(startDate);
            var end = DateTimeHelper.ToUtc(endDate);

            var report = await _reportService.GetPatientPaidServicesReportAsync(patientId, start, end);
            return Ok(report);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Получить аналитику популярности и востребованности платных услуг
    /// </summary>
    [HttpGet("popularity")]
    public async Task<IActionResult> GetServicePopularity(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var popularity = await _reportService.GetServicePopularityAsync(start, end);
            return Ok(popularity);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

