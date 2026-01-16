using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using System.Text;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для экспорта данных с поддержкой стриминга
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExportController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ExportController> _logger;

    public ExportController(
        RehabCenterDbContext context,
        ILogger<ExportController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Экспорт пациентов в CSV (стриминг)
    /// </summary>
    [HttpGet("patients")]
    [Produces("text/csv")]
    public async Task StreamPatientsExport(CancellationToken cancellationToken = default)
    {
        try
        {
            Response.ContentType = "text/csv; charset=utf-8";
            Response.Headers.Add("Content-Disposition", "attachment; filename=patients.csv");

            await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, leaveOpen: true);
            
            // Заголовки CSV
            await writer.WriteLineAsync("Id,FirstName,LastName,MiddleName,DateOfBirth,Gender,Phone,Email,HasActiveCourses,CreatedAt");

            // Стриминг по частям
            const int batchSize = 100;
            var offset = 0;
            var totalExported = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                var patients = await _context.Patients
                    .AsNoTracking()
                    .Where(p => !p.IsDeleted)
                    .OrderBy(p => p.Id)
                    .Skip(offset)
                    .Take(batchSize)
                    .Select(p => new
                    {
                        p.Id,
                        p.FirstName,
                        p.LastName,
                        p.MiddleName,
                        p.DateOfBirth,
                        Gender = p.Gender.ToString(),
                        p.Phone,
                        p.Email,
                        HasActiveCourses = p.RehabilitationCourses.Any(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active),
                        p.CreatedAt
                    })
                    .ToListAsync(cancellationToken);

                if (!patients.Any()) break;

                foreach (var patient in patients)
                {
                    var line = string.Join(",",
                        EscapeCsvField(patient.Id.ToString()),
                        EscapeCsvField(patient.FirstName ?? ""),
                        EscapeCsvField(patient.LastName ?? ""),
                        EscapeCsvField(patient.MiddleName ?? ""),
                        patient.DateOfBirth.ToString("yyyy-MM-dd"),
                        EscapeCsvField(patient.Gender),
                        EscapeCsvField(patient.Phone ?? ""),
                        EscapeCsvField(patient.Email ?? ""),
                        patient.HasActiveCourses ? "Yes" : "No",
                        patient.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));

                    await writer.WriteLineAsync(line);
                    totalExported++;
                }

                await writer.FlushAsync();
                offset += batchSize;

                _logger.LogDebug("Exported {Count} patients (total: {Total})", patients.Count, totalExported);
            }

            _logger.LogInformation("Patient export completed. Total exported: {Total}", totalExported);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Patient export was cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during patient export");
            throw;
        }
    }

    /// <summary>
    /// Экспорт назначений в CSV (стриминг)
    /// </summary>
    [HttpGet("appointments")]
    [Produces("text/csv")]
    public async Task StreamAppointmentsExport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Response.ContentType = "text/csv; charset=utf-8";
            Response.Headers.Add("Content-Disposition", 
                $"attachment; filename=appointments_{DateTime.UtcNow:yyyyMMdd}.csv");

            await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, leaveOpen: true);

            await writer.WriteLineAsync("Id,PatientName,StaffName,ServiceName,ScheduledDateTime,DurationMinutes,Status");

            const int batchSize = 100;
            var offset = 0;
            var totalExported = 0;

            var query = _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(a => a.ScheduledDateTime >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(a => a.ScheduledDateTime <= endDate.Value);

            while (!cancellationToken.IsCancellationRequested)
            {
                var appointments = await query
                    .OrderBy(a => a.ScheduledDateTime)
                    .Skip(offset)
                    .Take(batchSize)
                    .Select(a => new
                    {
                        a.Id,
                        PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                        StaffName = $"{a.Staff.FirstName} {a.Staff.LastName}",
                        ServiceName = a.Service.Name,
                        a.ScheduledDateTime,
                        a.DurationMinutes,
                        Status = a.Status.ToString()
                    })
                    .ToListAsync(cancellationToken);

                if (!appointments.Any()) break;

                foreach (var appointment in appointments)
                {
                    var line = string.Join(",",
                        EscapeCsvField(appointment.Id.ToString()),
                        EscapeCsvField(appointment.PatientName),
                        EscapeCsvField(appointment.StaffName),
                        EscapeCsvField(appointment.ServiceName),
                        appointment.ScheduledDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        appointment.DurationMinutes.ToString(),
                        EscapeCsvField(appointment.Status));

                    await writer.WriteLineAsync(line);
                    totalExported++;
                }

                await writer.FlushAsync();
                offset += batchSize;
            }

            _logger.LogInformation("Appointment export completed. Total exported: {Total}", totalExported);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during appointment export");
            throw;
        }
    }

    /// <summary>
    /// Экранирование полей CSV
    /// </summary>
    private static string EscapeCsvField(string field)
    {
        if (string.IsNullOrEmpty(field))
            return "";

        // Если поле содержит запятую, кавычки или перевод строки, заключаем в кавычки
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            // Экранируем кавычки двойными кавычками
            field = field.Replace("\"", "\"\"");
            return $"\"{field}\"";
        }

        return field;
    }
}

