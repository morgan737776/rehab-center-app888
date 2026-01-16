using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

public interface IReportGenerationService
{
    Task<StaffLoadReport> GenerateStaffLoadReportAsync(DateTime startDate, DateTime endDate);
    Task<ProgramEffectivenessReport> GenerateProgramEffectivenessReportAsync(Guid rehabProgramId);
    Task<BedOccupancyReport> GenerateBedOccupancyReportAsync(DateTime startDate, DateTime endDate);
    Task<AppointmentStatisticsReport> GenerateAppointmentStatisticsReportAsync(DateTime startDate, DateTime endDate);
    
    // V4.0: Auto-Summary - автоматическая генерация выписного эпикриза
    Task<DischargeSummaryDto> GenerateDischargeSummaryAsync(Guid encounterId, CancellationToken cancellationToken = default);
}

public class ReportGenerationService : IReportGenerationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ReportGenerationService>? _logger;

    public ReportGenerationService(
        RehabCenterDbContext context,
        ILogger<ReportGenerationService>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StaffLoadReport> GenerateStaffLoadReportAsync(DateTime startDate, DateTime endDate)
    {
        var staffData = await _context.Staff
            .Include(s => s.Appointments)
            .Where(s => s.Appointments.Any(a => 
                a.ScheduledDateTime >= startDate && 
                a.ScheduledDateTime <= endDate))
            .Select(s => new StaffLoadData
            {
                StaffId = s.Id,
                FullName = s.FullName,
                Position = s.Position,
                TotalAppointments = s.Appointments
                    .Count(a => a.ScheduledDateTime >= startDate && a.ScheduledDateTime <= endDate),
                CompletedAppointments = s.Appointments
                    .Count(a => a.ScheduledDateTime >= startDate && 
                           a.ScheduledDateTime <= endDate && 
                           a.Status == Core.Enums.AppointmentStatus.Completed),
                TotalHours = s.Appointments
                    .Where(a => a.ScheduledDateTime >= startDate && a.ScheduledDateTime <= endDate)
                    .Sum(a => (a.ActualEndTime.HasValue && a.ActualStartTime.HasValue) 
                        ? (a.ActualEndTime.Value - a.ActualStartTime.Value).TotalHours 
                        : 0.0)
            })
            .OrderByDescending(s => s.TotalHours)
            .ToListAsync();

        return new StaffLoadReport
        {
            StartDate = startDate,
            EndDate = endDate,
            StaffData = staffData,
            TotalStaff = staffData.Count,
            AverageHoursPerStaff = staffData.Any() ? staffData.Average(s => s.TotalHours) : 0
        };
    }

    public async Task<ProgramEffectivenessReport> GenerateProgramEffectivenessReportAsync(Guid rehabProgramId)
    {
        var courses = await _context.RehabilitationCourses
            .Include(c => c.Patient)
                .ThenInclude(p => p.ProgressMetrics)
            .Where(c => c.RehabProgramId == rehabProgramId && 
                   c.Status == Core.Enums.CourseStatus.Completed)
            .ToListAsync();

        var programData = courses.Select(c =>
        {
            var baselineMetrics = c.Patient.ProgressMetrics
                .Where(m => m.MeasurementDate >= c.StartDate && m.MeasurementDate <= c.StartDate.AddDays(7))
                .OrderBy(m => m.MeasurementDate)
                .FirstOrDefault();

            var endlineMetrics = c.Patient.ProgressMetrics
                .Where(m => c.EndDate.HasValue && m.MeasurementDate <= c.EndDate.Value && m.MeasurementDate >= c.EndDate.Value.AddDays(-7))
                .OrderByDescending(m => m.MeasurementDate)
                .FirstOrDefault();

            return new PatientProgramData
            {
                PatientId = c.PatientId,
                PatientName = c.Patient.FullName,
                CourseId = c.Id,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                BaselineVAS = baselineMetrics?.VASScore != null ? (int?)baselineMetrics.VASScore.Value : null,
                EndlineVAS = endlineMetrics?.VASScore != null ? (int?)endlineMetrics.VASScore.Value : null,
                Baseline6MWT = baselineMetrics?.SixMinuteWalkDistance,
                Endline6MWT = endlineMetrics?.SixMinuteWalkDistance,
                BaselineBarthel = baselineMetrics?.BarthelIndex,
                EndlineBarthel = endlineMetrics?.BarthelIndex
            };
        }).ToList();

        var improvementCount = programData.Count(p => 
            (p.EndlineVAS.HasValue && p.BaselineVAS.HasValue && p.EndlineVAS < p.BaselineVAS) ||
            (p.Endline6MWT.HasValue && p.Baseline6MWT.HasValue && p.Endline6MWT > p.Baseline6MWT) ||
            (p.EndlineBarthel.HasValue && p.BaselineBarthel.HasValue && p.EndlineBarthel > p.BaselineBarthel));

        return new ProgramEffectivenessReport
        {
            RehabProgramId = rehabProgramId,
            TotalPatients = programData.Count,
            ImprovementCount = improvementCount,
            ImprovementRate = programData.Count > 0 ? (double)improvementCount / programData.Count * 100 : 0,
            PatientData = programData,
            AverageVASImprovement = programData
                .Where(p => p.BaselineVAS.HasValue && p.EndlineVAS.HasValue)
                .Average(p => p.BaselineVAS.Value - p.EndlineVAS.Value),
            Average6MWTImprovement = programData
                .Where(p => p.Baseline6MWT.HasValue && p.Endline6MWT.HasValue)
                .Average(p => p.Endline6MWT.Value - p.Baseline6MWT.Value),
            AverageBarthelImprovement = programData
                .Where(p => p.BaselineBarthel.HasValue && p.EndlineBarthel.HasValue)
                .Average(p => p.EndlineBarthel.Value - p.BaselineBarthel.Value)
        };
    }

    public async Task<BedOccupancyReport> GenerateBedOccupancyReportAsync(DateTime startDate, DateTime endDate)
    {
        var totalBeds = await _context.Beds.CountAsync();
        var occupancies = await _context.BedOccupancies
            .Include(o => o.Bed)
            .Include(o => o.Patient)
            .Where(o => o.AdmissionDate <= endDate && 
                   (o.DischargeDate == null || o.DischargeDate >= startDate))
            .ToListAsync();

        var totalOccupiedBedDays = occupancies.Sum(o =>
        {
            var effectiveStart = o.AdmissionDate > startDate ? o.AdmissionDate : startDate;
            var effectiveEnd = (o.DischargeDate.HasValue && o.DischargeDate < endDate) 
                ? o.DischargeDate.Value 
                : endDate;
            return (effectiveEnd - effectiveStart).Days + 1;
        });

        var totalBedDays = totalBeds * ((endDate - startDate).Days + 1);
        var occupancyRate = totalBedDays > 0 ? (double)totalOccupiedBedDays / totalBedDays * 100 : 0;

        var completedStays = occupancies.Where(o => o.DischargeDate.HasValue).ToList();
        var averageLengthOfStay = completedStays.Any() 
            ? completedStays.Average(o => (o.DischargeDate!.Value - o.AdmissionDate).Days) 
            : 0;

        return new BedOccupancyReport
        {
            StartDate = startDate,
            EndDate = endDate,
            TotalBeds = totalBeds,
            OccupancyRate = occupancyRate,
            AverageLengthOfStay = averageLengthOfStay,
            TotalAdmissions = occupancies.Count(o => o.AdmissionDate >= startDate && o.AdmissionDate <= endDate),
            TotalDischarges = occupancies.Count(o => o.DischargeDate.HasValue && o.DischargeDate.Value >= startDate && o.DischargeDate.Value <= endDate)
        };
    }

    public async Task<AppointmentStatisticsReport> GenerateAppointmentStatisticsReportAsync(
        DateTime startDate, 
        DateTime endDate)
    {
        var appointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a => a.ScheduledDateTime >= startDate && a.ScheduledDateTime <= endDate)
            .ToListAsync();

        var total = appointments.Count;
        var completed = appointments.Count(a => a.Status == Core.Enums.AppointmentStatus.Completed);
        var cancelled = appointments.Count(a => a.Status == Core.Enums.AppointmentStatus.Cancelled);
        var noShow = appointments.Count(a => a.Status == Core.Enums.AppointmentStatus.NoShow);

        var byService = appointments
            .Where(a => a.Service != null)
            .GroupBy(a => a.Service!.Name)
            .Select(g => new ServiceStatistic
            {
                ServiceName = g.Key,
                Count = g.Count(),
                CompletionRate = g.Count() > 0 ? (double)g.Count(a => a.Status == Core.Enums.AppointmentStatus.Completed) / g.Count() * 100 : 0
            })
            .OrderByDescending(s => s.Count)
            .ToList();

        // Статистика по типам услуг (медицинские/социальные)
        var medicalAppointments = appointments
            .Where(a => a.Service != null && a.Service.ServiceType == Core.Enums.ServiceType.Medical)
            .ToList();
        var socialAppointments = appointments
            .Where(a => a.Service != null && a.Service.ServiceType == Core.Enums.ServiceType.Social)
            .ToList();

        // Уникальные пациенты по типам услуг
        var uniquePatientsMedical = medicalAppointments
            .Where(a => a.PatientId != null)
            .Select(a => a.PatientId)
            .Distinct()
            .Count();
        var uniquePatientsSocial = socialAppointments
            .Where(a => a.PatientId != null)
            .Select(a => a.PatientId)
            .Distinct()
            .Count();

        return new AppointmentStatisticsReport
        {
            StartDate = startDate,
            EndDate = endDate,
            TotalAppointments = total,
            CompletedAppointments = completed,
            CancelledAppointments = cancelled,
            NoShowAppointments = noShow,
            CompletionRate = total > 0 ? (double)completed / total * 100 : 0,
            CancellationRate = total > 0 ? (double)cancelled / total * 100 : 0,
            NoShowRate = total > 0 ? (double)noShow / total * 100 : 0,
            ServiceStatistics = byService,
            MedicalServicesCount = medicalAppointments.Count,
            SocialServicesCount = socialAppointments.Count,
            UniquePatientsMedicalServices = uniquePatientsMedical,
            UniquePatientsSocialServices = uniquePatientsSocial
        };
    }

    // V4.0: Auto-Summary - автоматическая генерация выписного эпикриза
    public async Task<DischargeSummaryDto> GenerateDischargeSummaryAsync(
        Guid encounterId,
        CancellationToken cancellationToken = default)
    {
        // 1. Получаем Encounter с полной информацией
        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .Include(e => e.Staff)
            .Include(e => e.Diagnoses)
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        var data = new DischargeSummaryDataDto();

        // 2. Информация о пациенте
        data.PatientInfo = new PatientInfoDto
        {
            FullName = $"{encounter.Patient.LastName} {encounter.Patient.FirstName} {encounter.Patient.MiddleName}".Trim(),
            DateOfBirth = encounter.Patient.DateOfBirth,
            Gender = encounter.Patient.Gender.ToString(),
            SNILS = encounter.Patient.SNILS
        };

        // 3. Даты Encounter
        data.EncounterDates = new EncounterDatesDto
        {
            StartTime = encounter.StartTime,
            EndTime = encounter.EndTime,
            DurationDays = encounter.EndTime.HasValue
                ? (int?)(encounter.EndTime.Value - encounter.StartTime).TotalDays
                : null
        };

        // 4. Диагнозы (основной + сопутствующие)
        var mainDiagnosis = encounter.Diagnoses
            .Where(d => !d.IsDeleted && d.Type == Core.Enums.DiagnosisType.Main)
            .Select(d => new DiagnosisDto
            {
                Id = d.Id,
                PatientId = encounter.PatientId,
                ICD10Code = d.ICD10Code,
                ICD10Description = d.Description,
                DiagnosisType = "main",
                DiagnosisDate = d.DiagnosedDate,
                Notes = d.Description
            })
            .FirstOrDefault();

        var secondaryDiagnoses = encounter.Diagnoses
            .Where(d => !d.IsDeleted && d.Type != Core.Enums.DiagnosisType.Main)
            .Select(d => new DiagnosisDto
            {
                Id = d.Id,
                PatientId = encounter.PatientId,
                ICD10Code = d.ICD10Code,
                ICD10Description = d.Description,
                DiagnosisType = d.Type.ToString().ToLower(),
                DiagnosisDate = d.DiagnosedDate,
                Notes = d.Description
            })
            .ToList();

        if (mainDiagnosis != null)
            data.Diagnoses.Add(mainDiagnosis);
        data.Diagnoses.AddRange(secondaryDiagnoses);

        // 5. Лекарства (из Orders)
        var medicationOrders = await _context.ClinicalOrders
            .Include(o => o.Drug)
            .Where(o => !o.IsDeleted &&
                       o.EncounterId == encounterId &&
                       o.Type == Core.Enums.OrderType.Medication &&
                       o.Status != Core.Enums.OrderStatus.Cancelled)
            .ToListAsync(cancellationToken);

        foreach (var order in medicationOrders)
        {
            var medication = new MedicationSummaryDto
            {
                DrugName = order.Drug?.Name ?? "Не указано",
                Instructions = order.Instructions
            };

            // Парсим Details JSONB для детальной информации
            if (!string.IsNullOrEmpty(order.Details))
            {
                try
                {
                    var details = JsonSerializer.Deserialize<Dictionary<string, object>>(order.Details);
                    if (details != null)
                    {
                        medication.Dose = details.ContainsKey("dose") ? details["dose"]?.ToString() : null;
                        medication.Frequency = details.ContainsKey("frequency") ? details["frequency"]?.ToString() : null;
                        medication.Route = details.ContainsKey("route") ? details["route"]?.ToString() : null;
                        medication.Duration = details.ContainsKey("duration") ? details["duration"]?.ToString() : null;
                        if (string.IsNullOrEmpty(medication.Instructions))
                            medication.Instructions = details.ContainsKey("instructions") ? details["instructions"]?.ToString() : null;
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Error parsing Details for Order {OrderId}", order.Id);
                }
            }

            // Если Details пусто, используем MedicationDetails
            if (string.IsNullOrEmpty(medication.Dose) && !string.IsNullOrEmpty(order.MedicationDetails))
            {
                try
                {
                    var medDetails = JsonSerializer.Deserialize<Dictionary<string, object>>(order.MedicationDetails);
                    if (medDetails != null)
                    {
                        medication.Dose = medDetails.ContainsKey("dose") ? medDetails["dose"]?.ToString() : null;
                        medication.Frequency = medDetails.ContainsKey("frequency") ? medDetails["frequency"]?.ToString() : null;
                        medication.Route = medDetails.ContainsKey("route") ? medDetails["route"]?.ToString() : null;
                        medication.Duration = medDetails.ContainsKey("duration") ? medDetails["duration"]?.ToString() : null;
                    }
                }
                catch { }
            }

            data.Medications.Add(medication);
        }

        // 6. Процедуры (из Orders)
        var procedureOrders = await _context.ClinicalOrders
            .Include(o => o.Service)
            .Where(o => !o.IsDeleted &&
                       o.EncounterId == encounterId &&
                       o.Type == Core.Enums.OrderType.Procedure &&
                       o.Status != Core.Enums.OrderStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var procedureGroups = procedureOrders
            .GroupBy(o => o.ServiceId)
            .Select(g => new ProcedureSummaryDto
            {
                ServiceName = g.First().Service?.Name ?? "Не указано",
                SessionsCount = g.Count(),
                Frequency = g.First().Instructions
            })
            .ToList();

        data.Procedures = procedureGroups;

        // 7. Динамика по шкалам (входящий vs исходящий)
        var scaleAssessments = await _context.RehabScaleAssessments
            .Include(a => a.Encounter)
            .Where(a => !a.IsDeleted &&
                       a.Encounter.PatientId == encounter.PatientId &&
                       (a.EncounterId == encounterId || 
                        a.Encounter.StartTime <= encounter.StartTime))
            .OrderBy(a => a.AssessmentDate)
            .ToListAsync(cancellationToken);

        // Группируем по типу шкалы
        var scaleGroups = scaleAssessments
            .GroupBy(a => a.ScaleType)
            .ToList();

        foreach (var group in scaleGroups)
        {
            var assessments = group.OrderBy(a => a.AssessmentDate).ToList();
            var admission = assessments.FirstOrDefault(a => a.AssessmentDate <= encounter.StartTime);
            var discharge = assessments.FirstOrDefault(a => a.EncounterId == encounterId);

            if (admission != null || discharge != null)
            {
                data.ScaleComparison = new ScaleComparisonDto
                {
                    ScaleType = group.Key,
                    AdmissionScore = admission?.TotalScore,
                    DischargeScore = discharge?.TotalScore,
                    ScoreChange = admission != null && discharge != null
                        ? discharge.TotalScore - admission.TotalScore
                        : null,
                    AdmissionInterpretation = admission?.Interpretation,
                    DischargeInterpretation = discharge?.Interpretation
                };
                break; // Берем первую найденную шкалу
            }
        }

        // 8. Рекомендации (из последнего SOAP Plan или Orders)
        var lastSoapDocument = await _context.ClinicalDocuments
            .Where(d => !d.IsDeleted &&
                       d.EncounterId == encounterId &&
                       d.TemplateType == "ProgressNote")
            .OrderByDescending(d => d.ExaminationDate)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastSoapDocument != null)
        {
            try
            {
                var structuredData = JsonSerializer.Deserialize<Dictionary<string, object>>(lastSoapDocument.StructuredData);
                if (structuredData != null && structuredData.ContainsKey("soap"))
                {
                    var soapData = JsonSerializer.Deserialize<Dictionary<string, object>>(structuredData["soap"].ToString() ?? "{}");
                    if (soapData != null && soapData.ContainsKey("plan"))
                    {
                        var planData = JsonSerializer.Deserialize<Dictionary<string, object>>(soapData["plan"].ToString() ?? "{}");
                        if (planData != null && planData.ContainsKey("recommendations"))
                        {
                            var recommendations = JsonSerializer.Deserialize<List<string>>(planData["recommendations"].ToString() ?? "[]");
                            if (recommendations != null)
                                data.Recommendations.AddRange(recommendations);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Error extracting recommendations from SOAP document");
            }
        }

        // 9. Генерируем HTML/Markdown содержимое
        var htmlContent = GenerateDischargeSummaryHtml(data, encounter);

        return new DischargeSummaryDto
        {
            Content = htmlContent,
            Data = data
        };
    }

    private string GenerateDischargeSummaryHtml(DischargeSummaryDataDto data, Core.Entities.Clinical.Encounter encounter)
    {
        var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; margin: 20px; }}
        h1 {{ color: #2c3e50; border-bottom: 2px solid #3498db; padding-bottom: 10px; }}
        h2 {{ color: #34495e; margin-top: 30px; }}
        table {{ border-collapse: collapse; width: 100%; margin: 20px 0; }}
        th, td {{ border: 1px solid #ddd; padding: 12px; text-align: left; }}
        th {{ background-color: #3498db; color: white; }}
        .section {{ margin: 20px 0; }}
        .highlight {{ background-color: #f0f8ff; padding: 10px; border-left: 4px solid #3498db; }}
    </style>
</head>
<body>
    <h1>ВЫПИСНОЙ ЭПИКРИЗ</h1>
    
    <div class=""section"">
        <h2>1. ИНФОРМАЦИЯ О ПАЦИЕНТЕ</h2>
        <table>
            <tr><th>ФИО</th><td>{data.PatientInfo?.FullName ?? "Не указано"}</td></tr>
            <tr><th>Дата рождения</th><td>{data.PatientInfo?.DateOfBirth:dd.MM.yyyy}</td></tr>
            <tr><th>Пол</th><td>{data.PatientInfo?.Gender ?? "Не указано"}</td></tr>
            <tr><th>СНИЛС</th><td>{data.PatientInfo?.SNILS ?? "Не указано"}</td></tr>
        </table>
    </div>

    <div class=""section"">
        <h2>2. ДАТЫ НАХОЖДЕНИЯ</h2>
        <table>
            <tr><th>Дата поступления</th><td>{data.EncounterDates?.StartTime:dd.MM.yyyy HH:mm}</td></tr>
            <tr><th>Дата выписки</th><td>{data.EncounterDates?.EndTime:dd.MM.yyyy HH:mm}</td></tr>
            <tr><th>Длительность</th><td>{data.EncounterDates?.DurationDays ?? 0} дней</td></tr>
        </table>
    </div>

    <div class=""section"">
        <h2>3. ДИАГНОЗЫ</h2>
        <table>
            <tr>
                <th>Тип</th>
                <th>МКБ-10</th>
                <th>Описание</th>
            </tr>";

        foreach (var diagnosis in data.Diagnoses)
        {
            html += $@"
            <tr>
                <td>{diagnosis.DiagnosisType ?? "Не указано"}</td>
                <td>{diagnosis.ICD10Code ?? "Не указано"}</td>
                <td>{diagnosis.ICD10Description ?? "Не указано"}</td>
            </tr>";
        }

        html += @"
        </table>
    </div>";

        if (data.Medications.Any())
        {
            html += @"
    <div class=""section"">
        <h2>4. ЛЕКАРСТВЕННАЯ ТЕРАПИЯ</h2>
        <table>
            <tr>
                <th>Препарат</th>
                <th>Доза</th>
                <th>Частота</th>
                <th>Способ введения</th>
                <th>Инструкции</th>
            </tr>";

            foreach (var med in data.Medications)
            {
                html += $@"
            <tr>
                <td>{med.DrugName}</td>
                <td>{med.Dose ?? "Не указано"}</td>
                <td>{med.Frequency ?? "Не указано"}</td>
                <td>{med.Route ?? "Не указано"}</td>
                <td>{med.Instructions ?? "Не указано"}</td>
            </tr>";
            }

            html += @"
        </table>
    </div>";
        }

        if (data.Procedures.Any())
        {
            html += @"
    <div class=""section"">
        <h2>5. ПРОВЕДЕННЫЕ ПРОЦЕДУРЫ</h2>
        <table>
            <tr>
                <th>Процедура</th>
                <th>Количество сеансов</th>
                <th>Частота</th>
            </tr>";

            foreach (var proc in data.Procedures)
            {
                html += $@"
            <tr>
                <td>{proc.ServiceName}</td>
                <td>{proc.SessionsCount ?? 0}</td>
                <td>{proc.Frequency ?? "Не указано"}</td>
            </tr>";
            }

            html += @"
        </table>
    </div>";
        }

        if (data.ScaleComparison != null)
        {
            html += $@"
    <div class=""section highlight"">
        <h2>6. ДИНАМИКА ПО ШКАЛЕ {data.ScaleComparison.ScaleType}</h2>
        <table>
            <tr>
                <th>Показатель</th>
                <th>При поступлении</th>
                <th>При выписке</th>
                <th>Изменение</th>
            </tr>
            <tr>
                <td>Балл</td>
                <td>{(data.ScaleComparison.AdmissionScore.HasValue ? data.ScaleComparison.AdmissionScore.Value.ToString() : "Не оценено")}</td>
                <td>{(data.ScaleComparison.DischargeScore.HasValue ? data.ScaleComparison.DischargeScore.Value.ToString() : "Не оценено")}</td>
                <td>{(data.ScaleComparison.ScoreChange.HasValue ? (data.ScaleComparison.ScoreChange.Value > 0 ? "+" : "") + data.ScaleComparison.ScoreChange.Value : "Не рассчитано")}</td>
            </tr>
            <tr>
                <td>Интерпретация</td>
                <td>{data.ScaleComparison.AdmissionInterpretation ?? "Не указано"}</td>
                <td>{data.ScaleComparison.DischargeInterpretation ?? "Не указано"}</td>
                <td>-</td>
            </tr>
        </table>
    </div>";
        }

        if (data.Recommendations.Any())
        {
            html += @"
    <div class=""section"">
        <h2>7. РЕКОМЕНДАЦИИ</h2>
        <ul>";

            foreach (var recommendation in data.Recommendations)
            {
                html += $@"
            <li>{recommendation}</li>";
            }

            html += @"
        </ul>
    </div>";
        }

        html += $@"
    <div class=""section"">
        <p><strong>Дата составления:</strong> {DateTime.UtcNow:dd.MM.yyyy HH:mm}</p>
        <p><strong>Врач:</strong> {encounter.Staff?.LastName} {encounter.Staff?.FirstName}</p>
    </div>
</body>
</html>";

        return html;
    }
}

// Report Models
public class StaffLoadReport
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<StaffLoadData> StaffData { get; set; } = new();
    public int TotalStaff { get; set; }
    public double AverageHoursPerStaff { get; set; }
}

public class StaffLoadData
{
    public Guid StaffId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public double TotalHours { get; set; }
}

public class ProgramEffectivenessReport
{
    public Guid RehabProgramId { get; set; }
    public int TotalPatients { get; set; }
    public int ImprovementCount { get; set; }
    public double ImprovementRate { get; set; }
    public List<PatientProgramData> PatientData { get; set; } = new();
    public double AverageVASImprovement { get; set; }
    public double Average6MWTImprovement { get; set; }
    public double AverageBarthelImprovement { get; set; }
}

public class PatientProgramData
{
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? BaselineVAS { get; set; }
    public int? EndlineVAS { get; set; }
    public double? Baseline6MWT { get; set; }
    public double? Endline6MWT { get; set; }
    public int? BaselineBarthel { get; set; }
    public int? EndlineBarthel { get; set; }
}

public class BedOccupancyReport
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalBeds { get; set; }
    public double OccupancyRate { get; set; }
    public double AverageLengthOfStay { get; set; }
    public int TotalAdmissions { get; set; }
    public int TotalDischarges { get; set; }
}

public class AppointmentStatisticsReport
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public int CancelledAppointments { get; set; }
    public int NoShowAppointments { get; set; }
    public double CompletionRate { get; set; }
    public double CancellationRate { get; set; }
    public double NoShowRate { get; set; }
    public List<ServiceStatistic> ServiceStatistics { get; set; } = new();
    
    // Статистика по типам услуг
    public int MedicalServicesCount { get; set; }
    public int SocialServicesCount { get; set; }
    public int UniquePatientsMedicalServices { get; set; }
    public int UniquePatientsSocialServices { get; set; }
}

public class ServiceStatistic
{
    public string ServiceName { get; set; } = string.Empty;
    public int Count { get; set; }
    public double CompletionRate { get; set; }
}















