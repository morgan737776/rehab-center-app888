using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehabilitation;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с курсами реабилитации и автоматизацией
/// </summary>
public class RehabilitationService : IRehabilitationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabilitationService> _logger;

    public RehabilitationService(
        RehabCenterDbContext context,
        ILogger<RehabilitationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<RehabilitationCourseDto> CreateCourseFromProgramAsync(
        Guid patientId,
        Guid programId,
        DateTime startDate,
        bool autoSchedule = true,
        CancellationToken cancellationToken = default)
    {
        var program = await _context.RehabPrograms
            .Include(p => p.Services)
                .ThenInclude(ps => ps.Service)
            .FirstOrDefaultAsync(p => p.Id == programId && !p.IsDeleted, cancellationToken);

        if (program == null)
            throw new KeyNotFoundException($"Программа реабилитации {programId} не найдена");

        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);

        if (patient == null)
            throw new KeyNotFoundException($"Пациент {patientId} не найден");

        var course = new RehabilitationCourse
        {
            PatientId = patientId,
            RehabProgramId = programId,
            StartDate = startDate,
            PlannedEndDate = CalculatePlannedEndDate(startDate, program),
            Status = CourseStatus.Planned,
            FormType = DetermineFormType(program)
        };

        _context.RehabilitationCourses.Add(course);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Создан курс реабилитации {CourseId} из программы {ProgramId} для пациента {PatientId}",
            course.Id, programId, patientId);

        // Автоматически создаем назначения из программы
        if (autoSchedule)
        {
            var appointments = await CreateAppointmentsFromProgramAsync(
                course.Id, programId, startDate, cancellationToken);
            
            _logger.LogInformation("Автоматически создано {Count} назначений для курса {CourseId}",
                appointments.Count, course.Id);
        }

        return MapToDto(course, program, patient);
    }

    public async Task<List<Appointment>> CreateAppointmentsFromProgramAsync(
        Guid courseId,
        Guid programId,
        DateTime startDate,
        CancellationToken cancellationToken = default)
    {
        var course = await _context.RehabilitationCourses
            .Include(c => c.Patient)
            .FirstOrDefaultAsync(c => c.Id == courseId && !c.IsDeleted, cancellationToken);

        if (course == null)
            throw new KeyNotFoundException($"Курс реабилитации {courseId} не найден");

        var program = await _context.RehabPrograms
            .Include(p => p.Services)
                .ThenInclude(ps => ps.Service)
            .FirstOrDefaultAsync(p => p.Id == programId && !p.IsDeleted, cancellationToken);

        if (program == null)
            throw new KeyNotFoundException($"Программа реабилитации {programId} не найдена");

        var appointments = new List<Appointment>();
        var currentDate = startDate;

        foreach (var programService in program.Services.OrderBy(ps => ps.SequenceOrder))
        {
            if (programService.Service == null)
                continue;

            // Вычисляем количество назначений
            var count = programService.RecommendedCount ?? 10; // По умолчанию 10
            var frequency = ParseFrequency(programService.RecommendedFrequency ?? "3 раза в неделю");

            for (int i = 0; i < count; i++)
            {
                var appointment = new Appointment
                {
                    PatientId = course.PatientId,
                    ServiceId = programService.ServiceId,
                    RehabProgramServiceId = programService.Id,
                    CourseId = courseId,
                    ScheduledDateTime = CalculateNextAppointment(currentDate, frequency, i),
                    DurationMinutes = programService.RecommendedDuration ?? programService.Service.DurationMinutes,
                    Status = AppointmentStatus.Scheduled,
                    FormType = course.FormType,
                    Notes = $"Автоматически создано из программы: {program.Name}. {programService.Notes}"
                };

                // Назначаем персонал (можно улучшить логику подбора)
                var availableStaff = await FindAvailableStaffAsync(
                    programService.Service.RequiredQualification,
                    appointment.ScheduledDateTime,
                    cancellationToken);

                if (availableStaff != null)
                {
                    appointment.StaffId = availableStaff.Id;
                }

                appointments.Add(appointment);
            }

            // Обновляем дату для следующей услуги
            currentDate = appointments.Last().ScheduledDateTime.AddDays(1);
        }

        await _context.Appointments.AddRangeAsync(appointments, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return appointments;
    }

    public async Task<List<RehabProgramRecommendationDto>> RecommendProgramsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .Include(p => p.Encounters)
                .ThenInclude(e => e.Diagnoses)
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);

        if (patient == null)
            throw new KeyNotFoundException($"Пациент {patientId} не найден");

        var recommendations = new List<RehabProgramRecommendationDto>();

        // Получаем диагнозы пациента (ICD-10 коды)
        var patientDiagnoses = patient.Encounters
            .SelectMany(e => e.Diagnoses)
            .Where(d => !string.IsNullOrEmpty(d.ICD10Code))
            .Select(d => d.ICD10Code)
            .Distinct()
            .ToList();

        // TODO: Получить МКФ оценки пациента (когда будет реализована сущность ICFAssessment)
        // var patientICFScores = await GetPatientICFScoresAsync(patientId, cancellationToken);

        // Находим программы с их связями
        var allPrograms = await _context.RehabPrograms
            .Include(p => p.Services)
            .Include(p => p.DiagnosisMappings)
            .Include(p => p.ICFMappings)
                .ThenInclude(m => m.ICFCode)
            .Where(p => !p.IsDeleted && p.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var program in allPrograms)
        {
            var matchScore = 0;
            var matchReasons = new List<string>();
            var matchingDiagnoses = new List<string>();
            var matchingICFCodes = new List<string>();

            // Проверяем соответствие по диагнозам
            foreach (var diagnosisCode in patientDiagnoses)
            {
                // Ищем точное совпадение
                var exactMatch = program.DiagnosisMappings
                    .FirstOrDefault(m => m.ICD10Code == diagnosisCode && 
                                         m.Type == DiagnosisMappingType.Primary &&
                                         !m.IsDeleted);
                
                if (exactMatch != null)
                {
                    matchScore += 100 + exactMatch.Priority;
                    matchReasons.Add($"Точное соответствие диагнозу: {diagnosisCode}");
                    matchingDiagnoses.Add(diagnosisCode);
                    continue;
                }

                // Ищем частичное совпадение (например, "I6" для всех инсультов)
                var partialMatch = program.DiagnosisMappings
                    .Where(m => diagnosisCode.StartsWith(m.ICD10Code) && 
                               m.Type == DiagnosisMappingType.Primary &&
                               !m.IsDeleted)
                    .OrderByDescending(m => m.ICD10Code.Length) // Более длинные коды имеют приоритет
                    .FirstOrDefault();

                if (partialMatch != null)
                {
                    matchScore += 80 + partialMatch.Priority;
                    matchReasons.Add($"Частичное соответствие диагнозу: {diagnosisCode} (по коду {partialMatch.ICD10Code})");
                    matchingDiagnoses.Add(diagnosisCode);
                }

                // Проверяем противопоказания
                var contraindication = program.DiagnosisMappings
                    .FirstOrDefault(m => (m.ICD10Code == diagnosisCode || diagnosisCode.StartsWith(m.ICD10Code)) &&
                                         m.Type == DiagnosisMappingType.Contraindication &&
                                         !m.IsDeleted);

                if (contraindication != null)
                {
                    // Программа противопоказана - исключаем из рекомендаций
                    matchScore = -1000;
                    matchReasons.Add($"ПРОТИВОПОКАЗАНИЕ: {diagnosisCode}");
                    break;
                }
            }

            // TODO: Проверяем соответствие по МКФ кодам (когда будет реализована сущность ICFAssessment)
            // foreach (var icfScore in patientICFScores)
            // {
            //     var icfMapping = program.ICFMappings
            //         .FirstOrDefault(m => m.ICFCodeId == icfScore.ICFCodeId && !m.IsDeleted);
            //     
            //     if (icfMapping != null)
            //     {
            //         var score = icfScore.Score;
            //         var inRange = (!icfMapping.MinScore.HasValue || score >= icfMapping.MinScore.Value) &&
            //                      (!icfMapping.MaxScore.HasValue || score <= icfMapping.MaxScore.Value);
            //         
            //         if (inRange)
            //         {
            //             matchScore += icfMapping.IsRequired ? 100 : 50;
            //             matchScore += icfMapping.Priority;
            //             matchReasons.Add($"Соответствие МКФ коду: {icfMapping.ICFCode.Code}");
            //             matchingICFCodes.Add(icfMapping.ICFCode.Code);
            //         }
            //     }
            // }

            // Если программа не исключена противопоказаниями и имеет положительный score
            if (matchScore > 0)
            {
                recommendations.Add(new RehabProgramRecommendationDto
                {
                    ProgramId = program.Id,
                    ProgramName = program.Name,
                    ProgramType = program.Type,
                    Description = program.Description,
                    MatchScore = matchScore,
                    MatchReason = string.Join("; ", matchReasons),
                    ServicesCount = program.Services.Count(s => !s.IsDeleted),
                    MatchingDiagnoses = matchingDiagnoses,
                    MatchingICFCodes = matchingICFCodes
                });
            }
        }

        return recommendations.OrderByDescending(r => r.MatchScore).ToList();
    }

    public async Task<ProgramComplianceCheckDto> CheckProgramComplianceAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await _context.RehabilitationCourses
            .Include(c => c.RehabProgram)
                .ThenInclude(p => p!.Services)
            .Include(c => c.Appointments)
            .FirstOrDefaultAsync(c => c.Id == courseId && !c.IsDeleted, cancellationToken);

        if (course == null)
            throw new KeyNotFoundException($"Курс реабилитации {courseId} не найден");

        if (course.RehabProgram == null)
            return new ProgramComplianceCheckDto
            {
                CourseId = courseId,
                IsCompliant = false,
                CompliancePercentage = 0,
                Issues = new List<string> { "Курс не связан с программой реабилитации" }
            };

        var programServices = course.RehabProgram.Services.ToList();
        var courseAppointments = course.Appointments
            .Where(a => !a.IsDeleted)
            .ToList();

        var issues = new List<string>();
        var completedServices = new HashSet<Guid>();

        foreach (var programService in programServices)
        {
            var serviceAppointments = courseAppointments
                .Where(a => a.RehabProgramServiceId == programService.Id)
                .ToList();

            if (programService.IsRequired && serviceAppointments.Count == 0)
            {
                issues.Add($"Отсутствуют назначения для обязательной услуги: {programService.Service?.Name ?? "Неизвестно"}");
            }

            if (programService.RecommendedCount.HasValue && 
                serviceAppointments.Count < programService.RecommendedCount.Value)
            {
                issues.Add($"Недостаточно назначений для услуги {programService.Service?.Name ?? "Неизвестно"}: " +
                    $"требуется {programService.RecommendedCount}, создано {serviceAppointments.Count}");
            }

            if (serviceAppointments.Any())
            {
                completedServices.Add(programService.ServiceId);
            }
        }

        var compliancePercentage = programServices.Count > 0
            ? (completedServices.Count * 100) / programServices.Count
            : 0;

        return new ProgramComplianceCheckDto
        {
            CourseId = courseId,
            ProgramId = course.RehabProgramId,
            ProgramName = course.RehabProgram.Name,
            IsCompliant = issues.Count == 0,
            CompliancePercentage = compliancePercentage,
            RequiredServicesCount = programServices.Count(s => s.IsRequired),
            CompletedServicesCount = completedServices.Count,
            Issues = issues
        };
    }

    // Вспомогательные методы

    private DateTime? CalculatePlannedEndDate(DateTime startDate, RehabProgram program)
    {
        // Вычисляем дату окончания на основе услуг программы
        var totalDays = program.Services
            .Where(s => s.RecommendedCount.HasValue)
            .Sum(s => s.RecommendedCount.Value * 2); // Примерно 2 дня на процедуру

        return startDate.AddDays(totalDays);
    }

    private RehabFormType DetermineFormType(RehabProgram program)
    {
        // Определяем тип формы реабилитации на основе типа программы
        if (program.Type.Contains("Мобильная"))
            return RehabFormType.Mobile;
        
        return RehabFormType.Inpatient;
    }

    private DateTime CalculateNextAppointment(DateTime startDate, Frequency frequency, int index)
    {
        return frequency switch
        {
            Frequency.Daily => startDate.AddDays(index),
            Frequency.ThreeTimesPerWeek => startDate.AddDays(index * 2),
            Frequency.TwicePerWeek => startDate.AddDays(index * 3),
            Frequency.Weekly => startDate.AddDays(index * 7),
            _ => startDate.AddDays(index * 2)
        };
    }

    private Frequency ParseFrequency(string? frequency)
    {
        if (string.IsNullOrEmpty(frequency))
            return Frequency.ThreeTimesPerWeek;

        var lower = frequency.ToLower();
        if (lower.Contains("ежедневно") || lower.Contains("каждый день"))
            return Frequency.Daily;
        if (lower.Contains("3 раза") || lower.Contains("три раза"))
            return Frequency.ThreeTimesPerWeek;
        if (lower.Contains("2 раза") || lower.Contains("два раза"))
            return Frequency.TwicePerWeek;
        if (lower.Contains("раз в неделю") || lower.Contains("еженедельно"))
            return Frequency.Weekly;

        return Frequency.ThreeTimesPerWeek;
    }

    private async Task<Staff?> FindAvailableStaffAsync(
        string? qualification,
        DateTime scheduledDateTime,
        CancellationToken cancellationToken)
    {
        // Упрощенная логика - находим первого доступного сотрудника
        // TODO: Улучшить логику подбора персонала
        return await _context.Staff
            .Where(s => !s.IsDeleted && s.IsActive)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private RehabilitationCourseDto MapToDto(
        RehabilitationCourse course,
        RehabProgram program,
        Patient patient)
    {
        return new RehabilitationCourseDto
        {
            Id = course.Id,
            PatientId = course.PatientId,
            PatientName = patient.FullName,
            Type = course.FormType.ToString(),
            Status = course.Status.ToString(),
            StartDate = course.StartDate,
            PlannedEndDate = course.PlannedEndDate,
            EndDate = course.EndDate,
            ProgramName = program.Name
        };
    }

    private enum Frequency
    {
        Daily,
        ThreeTimesPerWeek,
        TwicePerWeek,
        Weekly
    }
}

/// <summary>
/// Результат проверки соответствия курса программе
/// </summary>
public class ProgramComplianceCheckDto
{
    public Guid CourseId { get; set; }
    public Guid? ProgramId { get; set; }
    public string? ProgramName { get; set; }
    public bool IsCompliant { get; set; }
    public int CompliancePercentage { get; set; }
    public int RequiredServicesCount { get; set; }
    public int CompletedServicesCount { get; set; }
    public List<string> Issues { get; set; } = new();
}

