using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для экспорта данных в различные форматы
/// </summary>
public class ExportService : IExportService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ExportService> _logger;

    public ExportService(
        RehabCenterDbContext context,
        ILogger<ExportService> logger)
    {
        _context = context;
        _logger = logger;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> ExportPatientsToExcelAsync(List<Guid>? patientIds = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Patients.Where(p => !p.IsDeleted);
        
        if (patientIds != null && patientIds.Any())
        {
            query = query.Where(p => patientIds.Contains(p.Id));
        }

        var patients = await query
            .Include(p => p.Diagnoses)
            .ToListAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Пациенты");

        // Заголовки
        worksheet.Cell(1, 1).Value = "ФИО";
        worksheet.Cell(1, 2).Value = "Дата рождения";
        worksheet.Cell(1, 3).Value = "СНИЛС";
        worksheet.Cell(1, 4).Value = "Телефон";
        worksheet.Cell(1, 5).Value = "Адрес";
        worksheet.Cell(1, 6).Value = "Диагнозы";
        worksheet.Cell(1, 7).Value = "Дата создания";

        var headerRange = worksheet.Range(1, 1, 1, 7);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        // Данные
        for (int i = 0; i < patients.Count; i++)
        {
            var patient = patients[i];
            var row = i + 2;
            worksheet.Cell(row, 1).Value = $"{patient.LastName} {patient.FirstName} {patient.MiddleName}".Trim();
            worksheet.Cell(row, 2).Value = patient.DateOfBirth;
            worksheet.Cell(row, 3).Value = patient.SNILS ?? "";
            worksheet.Cell(row, 4).Value = patient.Phone ?? "";
            worksheet.Cell(row, 5).Value = patient.Address ?? "";
            worksheet.Cell(row, 6).Value = string.Join(", ", patient.Diagnoses.Select(d => d.ICD10Code));
            worksheet.Cell(row, 7).Value = patient.CreatedAt;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportPatientsToCsvAsync(List<Guid>? patientIds = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Patients.Where(p => !p.IsDeleted);
        
        if (patientIds != null && patientIds.Any())
        {
            query = query.Where(p => patientIds.Contains(p.Id));
        }

        var patients = await query
            .Include(p => p.Diagnoses)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("ФИО,Дата рождения,СНИЛС,Телефон,Адрес,Диагнозы,Дата создания");

        foreach (var patient in patients)
        {
            var fullName = $"{patient.LastName} {patient.FirstName} {patient.MiddleName}".Trim();
            var diagnoses = string.Join("; ", patient.Diagnoses.Select(d => d.ICD10Code));
            csv.AppendLine($"{EscapeCsv(fullName)},{patient.DateOfBirth:yyyy-MM-dd},{EscapeCsv(patient.SNILS ?? "")},{EscapeCsv(patient.Phone ?? "")},{EscapeCsv(patient.Address ?? "")},{EscapeCsv(diagnoses)},{patient.CreatedAt:yyyy-MM-dd HH:mm:ss}");
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    public async Task<byte[]> ExportScheduleToICalAsync(DateTime startDate, DateTime endDate, Guid? staffId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Appointments
            .Where(a => !a.IsDeleted && a.ScheduledDateTime >= startDate && a.ScheduledDateTime <= endDate);

        if (staffId.HasValue)
        {
            query = query.Where(a => a.StaffId == staffId.Value);
        }

        var appointments = await query
            .Include(a => a.Patient)
            .Include(a => a.Staff)
            .Include(a => a.Service)
            .ToListAsync(cancellationToken);

        var ical = new StringBuilder();
        ical.AppendLine("BEGIN:VCALENDAR");
        ical.AppendLine("VERSION:2.0");
        ical.AppendLine("PRODID:-//RehabCenter//Schedule Export//RU");
        ical.AppendLine("CALSCALE:GREGORIAN");
        ical.AppendLine("METHOD:PUBLISH");

        foreach (var appointment in appointments)
        {
            ical.AppendLine("BEGIN:VEVENT");
            ical.AppendLine($"UID:{appointment.Id}@rehabcenter.ru");
            ical.AppendLine($"DTSTART:{appointment.ScheduledDateTime:yyyyMMddTHHmmss}Z");
            var endTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes);
            ical.AppendLine($"DTEND:{endTime:yyyyMMddTHHmmss}Z");
            
            // Формируем данные для iCal события
            var serviceName = appointment.Service != null ? appointment.Service.Name : "Назначение";
            var serviceNameEscaped = EscapeIcalText(serviceName);
            ical.AppendLine($"SUMMARY:{serviceNameEscaped}");
            
            var patientLastName = appointment.Patient?.LastName ?? "";
            var patientFirstName = appointment.Patient?.FirstName ?? "";
            var patientName = $"{patientLastName} {patientFirstName}";
            var staffLastName = appointment.Staff?.LastName ?? "";
            var staffFirstName = appointment.Staff?.FirstName ?? "";
            var staffName = $"{staffLastName} {staffFirstName}";
            var description = $"Пациент: {patientName}\\nСотрудник: {staffName}";
            var descriptionEscaped = EscapeIcalText(description);
            ical.AppendLine($"DESCRIPTION:{descriptionEscaped}");
            
            var serviceLocation = appointment.LocationAddress != null ? appointment.LocationAddress : "";
            var locationEscaped = EscapeIcalText(serviceLocation);
            ical.AppendLine($"LOCATION:{locationEscaped}");
            
            ical.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmss}Z");
            ical.AppendLine("END:VEVENT");
        }

        ical.AppendLine("END:VCALENDAR");

        return Encoding.UTF8.GetBytes(ical.ToString());
    }

    public Task<byte[]> ExportStatisticsToPdfAsync(Dictionary<string, object> statistics, CancellationToken cancellationToken = default)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(20);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12));

                page.Header()
                    .Text("Статистика")
                    .SemiBold().FontSize(24).FontColor(Colors.Blue.Medium);

                page.Content()
                    .PaddingVertical(10)
                    .Column(column =>
                    {
                        column.Spacing(20);

                        foreach (var stat in statistics)
                        {
                            column.Item()
                                .Row(row =>
                                {
                                    row.AutoItem()
                                        .Text($"{stat.Key}:")
                                        .SemiBold();
                                    row.RelativeItem()
                                        .AlignRight()
                                        .Text(stat.Value?.ToString() ?? "");
                                });
                        }
                    });

                    page.Footer()
                    .AlignCenter()
                    .Text($"Сформировано: {DateTime.UtcNow:dd.MM.yyyy HH:mm}");
            });
        });

        return Task.FromResult(document.GeneratePdf());
    }

    public async Task<string> ExportEMKToFHIRAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .Include(p => p.Diagnoses)
            .Include(p => p.Medications)
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);

        if (patient == null)
            throw new ArgumentException("Пациент не найден");

        // Создаем FHIR Patient ресурс
        var fhirPatient = new
        {
            resourceType = "Patient",
            id = patient.Id.ToString(),
            identifier = new[]
            {
                !string.IsNullOrEmpty(patient.SNILS) ? new { system = "urn:oid:1.2.643.100.3", value = patient.SNILS } : null,
                !string.IsNullOrEmpty(patient.MedicalPolicy) ? new { system = "urn:oid:1.2.643.5.1.13", value = patient.MedicalPolicy } : null
            }.Where(i => i != null),
            name = new[]
            {
                new
                {
                    family = patient.LastName,
                    given = new[] { patient.FirstName, patient.MiddleName }.Where(n => !string.IsNullOrEmpty(n)),
                    use = "official"
                }
            },
            gender = patient.Gender == RehabCenter.Core.Enums.Gender.Male ? "male" : patient.Gender == RehabCenter.Core.Enums.Gender.Female ? "female" : "unknown",
            birthDate = patient.DateOfBirth.ToString("yyyy-MM-dd"),
            address = !string.IsNullOrEmpty(patient.Address) ? new[]
            {
                new
                {
                    text = patient.Address,
                    use = "home"
                }
            } : null,
            telecom = !string.IsNullOrEmpty(patient.Phone) ? new[]
            {
                new
                {
                    system = "phone",
                    value = patient.Phone,
                    use = "mobile"
                }
            } : null
        };

        return System.Text.Json.JsonSerializer.Serialize(fhirPatient, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<byte[]> ExportSocialMonitoringToExcelAsync(DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-3);
        var end = endDate ?? DateTime.UtcNow;

        var callRecords = await _context.CallRecords
            .Where(cr => !cr.IsDeleted && cr.CallDateTime >= start && cr.CallDateTime <= end)
            .Include(cr => cr.Operator)
            .Include(cr => cr.Patient)
            .ToListAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Социальный мониторинг");

        // Заголовки
        worksheet.Cell(1, 1).Value = "Дата и время";
        worksheet.Cell(1, 2).Value = "Оператор";
        worksheet.Cell(1, 3).Value = "Пациент";
        worksheet.Cell(1, 4).Value = "Телефон";
        worksheet.Cell(1, 5).Value = "Статус";
        worksheet.Cell(1, 6).Value = "Комментарий";

        var headerRange = worksheet.Range(1, 1, 1, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        // Данные
        for (int i = 0; i < callRecords.Count; i++)
        {
            var record = callRecords[i];
            var row = i + 2;
            worksheet.Cell(row, 1).Value = record.CallDateTime;
            worksheet.Cell(row, 2).Value = record.Operator != null ? $"{record.Operator.LastName} {record.Operator.FirstName}" : "";
            worksheet.Cell(row, 3).Value = record.Patient != null ? $"{record.Patient.LastName} {record.Patient.FirstName}" : "";
            worksheet.Cell(row, 4).Value = record.Phone ?? "";
            worksheet.Cell(row, 5).Value = record.Status.ToString();
            worksheet.Cell(row, 6).Value = record.Notes ?? "";
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    private string EscapeIcalText(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        return value.Replace("\\", "\\\\").Replace(",", "\\,").Replace(";", "\\;").Replace("\n", "\\n");
    }
}

