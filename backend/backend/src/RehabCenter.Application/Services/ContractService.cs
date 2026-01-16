using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Contracts;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class ContractService : IContractService
{
    private readonly RehabCenterDbContext _context;

    public ContractService(RehabCenterDbContext context)
    {
        _context = context;
    }

    public async Task<ContractDto> CreateContractAsync(CreateContractDto dto)
    {
        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            Type = dto.Type,
            Number = dto.Number,
            ReferralSource = dto.ReferralSource,
            PatientId = dto.PatientId,
            FullName = dto.FullName,
            ContractNumber = dto.ContractNumber,
            ContractDate = dto.ContractDate,
            CourseType = dto.CourseType,
            Gender = dto.Gender,
            DateOfBirth = dto.DateOfBirth,
            Age = dto.Age ?? CalculateAge(dto.DateOfBirth),
            Address = dto.Address,
            PrimaryPhone = dto.PrimaryPhone,
            SecondaryPhone = dto.SecondaryPhone,
            District = dto.District,
            Okrug = dto.Okrug,
            LegalCapacity = dto.LegalCapacity,
            DisabilityGroup = dto.DisabilityGroup,
            MainDiagnosis = dto.MainDiagnosis,
            ConcomitantDiseases = dto.ConcomitantDiseases,
            CRI = dto.CRI,
            DisabilityValidityPeriod = dto.DisabilityValidityPeriod,
            SNILS = dto.SNILS,
            MobilityRestriction = dto.MobilityRestriction,
            MobilityMethod = dto.MobilityMethod,
            ClinicAddress = dto.ClinicAddress,
            ServiceActDate = dto.ServiceActDate,
            ClosingMonth = dto.ClosingMonth,
            Physiotherapy = dto.Physiotherapy,
            LaserTherapy = dto.LaserTherapy,
            Magnetotherapy = dto.Magnetotherapy,
            LightTherapy = dto.LightTherapy,
            Electrotherapy = dto.Electrotherapy,
            Darsonvalization = dto.Darsonvalization,
            Phonophoresis = dto.Phonophoresis,
            Mechanotherapy = dto.Mechanotherapy,
            Kinesiotaping = dto.Kinesiotaping,
            BiofeedbackTherapy = dto.BiofeedbackTherapy,
            TherapeuticExercise = dto.TherapeuticExercise,
            TherapeuticMassage = dto.TherapeuticMassage,
            ManualMassage = dto.ManualMassage,
            ApparatusLymphaticDrainageMassage = dto.ApparatusLymphaticDrainageMassage,
            LogopedicAssistanceTotal = dto.LogopedicAssistanceTotal,
            LogopedicExamination = dto.LogopedicExamination,
            LogopedicSession = dto.LogopedicSession,
            LogopedicMassage = dto.LogopedicMassage,
            Observation = dto.Observation,
            HealthStatusAssessment = dto.HealthStatusAssessment,
            DisabilityCapabilitiesDiagnosis = dto.DisabilityCapabilitiesDiagnosis,
            ECG = dto.ECG,
            SelfCareSkillsRestoration = dto.SelfCareSkillsRestoration,
            SocioEnvironmentalCounseling = dto.SocioEnvironmentalCounseling,
            PedagogicalEducation = dto.PedagogicalEducation,
            PsychologicalCounseling = dto.PsychologicalCounseling,
            PsychologicalDiagnostics = dto.PsychologicalDiagnostics,
            PsychologicalCorrection = dto.PsychologicalCorrection,
            // ИТОГО КУРСОВ - заполняется только вручную сотрудником, не рассчитывается автоматически
            TotalCourses = dto.TotalCourses,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8] // Инициализируем RowVersion для Optimistic Concurrency
        };

        // Генерируем случайное значение для RowVersion
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
        {
            rng.GetBytes(contract.RowVersion);
        }

        _context.Contracts.Add(contract);
        await _context.SaveChangesAsync();

        return await MapToDtoAsync(contract);
    }

    public async Task<ContractDto> UpdateContractAsync(UpdateContractDto dto)
    {
        var contract = await _context.Contracts
            .Include(c => c.Patient)
            .FirstOrDefaultAsync(c => c.Id == dto.Id && !c.IsDeleted);

        if (contract == null)
            throw new Exception("Договор не найден");

        contract.Type = dto.Type;
        contract.Number = dto.Number;
        contract.ReferralSource = dto.ReferralSource;
        contract.PatientId = dto.PatientId;
        contract.FullName = dto.FullName;
        contract.ContractNumber = dto.ContractNumber;
        contract.ContractDate = dto.ContractDate;
        contract.CourseType = dto.CourseType;
        contract.Gender = dto.Gender;
        contract.DateOfBirth = dto.DateOfBirth;
        contract.Age = dto.Age ?? CalculateAge(dto.DateOfBirth);
        contract.Address = dto.Address;
        contract.PrimaryPhone = dto.PrimaryPhone;
        contract.SecondaryPhone = dto.SecondaryPhone;
        contract.District = dto.District;
        contract.Okrug = dto.Okrug;
        contract.LegalCapacity = dto.LegalCapacity;
        contract.DisabilityGroup = dto.DisabilityGroup;
        contract.MainDiagnosis = dto.MainDiagnosis;
        contract.ConcomitantDiseases = dto.ConcomitantDiseases;
        contract.CRI = dto.CRI;
        contract.DisabilityValidityPeriod = dto.DisabilityValidityPeriod;
        contract.SNILS = dto.SNILS;
        contract.MobilityRestriction = dto.MobilityRestriction;
        contract.MobilityMethod = dto.MobilityMethod;
        contract.ClinicAddress = dto.ClinicAddress;
        contract.ServiceActDate = dto.ServiceActDate;
        contract.ClosingMonth = dto.ClosingMonth;
        contract.Physiotherapy = dto.Physiotherapy;
        contract.LaserTherapy = dto.LaserTherapy;
        contract.Magnetotherapy = dto.Magnetotherapy;
        contract.LightTherapy = dto.LightTherapy;
        contract.Electrotherapy = dto.Electrotherapy;
        contract.Darsonvalization = dto.Darsonvalization;
        contract.Phonophoresis = dto.Phonophoresis;
        contract.Mechanotherapy = dto.Mechanotherapy;
        contract.Kinesiotaping = dto.Kinesiotaping;
        contract.BiofeedbackTherapy = dto.BiofeedbackTherapy;
        contract.TherapeuticExercise = dto.TherapeuticExercise;
        contract.TherapeuticMassage = dto.TherapeuticMassage;
        contract.ManualMassage = dto.ManualMassage;
        contract.ApparatusLymphaticDrainageMassage = dto.ApparatusLymphaticDrainageMassage;
        contract.LogopedicAssistanceTotal = dto.LogopedicAssistanceTotal;
        contract.LogopedicExamination = dto.LogopedicExamination;
        contract.LogopedicSession = dto.LogopedicSession;
        contract.LogopedicMassage = dto.LogopedicMassage;
        contract.Observation = dto.Observation;
        contract.HealthStatusAssessment = dto.HealthStatusAssessment;
        contract.DisabilityCapabilitiesDiagnosis = dto.DisabilityCapabilitiesDiagnosis;
        contract.ECG = dto.ECG;
        contract.SelfCareSkillsRestoration = dto.SelfCareSkillsRestoration;
        contract.SocioEnvironmentalCounseling = dto.SocioEnvironmentalCounseling;
        contract.PedagogicalEducation = dto.PedagogicalEducation;
        contract.PsychologicalCounseling = dto.PsychologicalCounseling;
        contract.PsychologicalDiagnostics = dto.PsychologicalDiagnostics;
            contract.PsychologicalCorrection = dto.PsychologicalCorrection;
        // ИТОГО КУРСОВ - заполняется только вручную сотрудником, не рассчитывается автоматически
        contract.TotalCourses = dto.TotalCourses;
        contract.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await MapToDtoAsync(contract);
    }

    public async Task<bool> DeleteContractAsync(Guid id)
    {
        var contract = await _context.Contracts
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        if (contract == null)
            return false;

        contract.IsDeleted = true;
        contract.DeletedAt = DateTime.UtcNow;
        contract.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ContractDto?> GetContractByIdAsync(Guid id)
    {
        var contract = await _context.Contracts
            .Include(c => c.Patient)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        if (contract == null)
            return null;

        return await MapToDtoAsync(contract);
    }

    public async Task<(List<ContractDto> contracts, int totalCount)> GetContractsAsync(
        ContractType? type = null,
        string? search = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int page = 1,
        int pageSize = 100)
    {
        var query = _context.Contracts
            .Include(c => c.Patient)
            .AsNoTracking()
            .Where(c => !c.IsDeleted);

        if (type.HasValue)
            query = query.Where(c => c.Type == type.Value);

        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower().Trim();
            query = query.Where(c =>
                c.FullName.ToLower().Contains(searchLower) ||
                c.ContractNumber.ToLower().Contains(searchLower) ||
                (!string.IsNullOrEmpty(c.SNILS) && c.SNILS.ToLower().Contains(searchLower)) ||
                (!string.IsNullOrEmpty(c.PrimaryPhone) && c.PrimaryPhone.ToLower().Contains(searchLower)) ||
                (!string.IsNullOrEmpty(c.SecondaryPhone) && c.SecondaryPhone.ToLower().Contains(searchLower)) ||
                (!string.IsNullOrEmpty(c.Address) && c.Address.ToLower().Contains(searchLower)) ||
                (!string.IsNullOrEmpty(c.MainDiagnosis) && c.MainDiagnosis.ToLower().Contains(searchLower)) ||
                (c.Number.HasValue && c.Number.Value.ToString().Contains(searchLower)) ||
                (c.Patient != null && (
                    (c.Patient.FirstName + " " + c.Patient.LastName).ToLower().Contains(searchLower) ||
                    (!string.IsNullOrEmpty(c.Patient.MiddleName) && (c.Patient.FirstName + " " + c.Patient.MiddleName + " " + c.Patient.LastName).ToLower().Contains(searchLower)) ||
                    (!string.IsNullOrEmpty(c.Patient.SNILS) && c.Patient.SNILS.ToLower().Contains(searchLower)) ||
                    (!string.IsNullOrEmpty(c.Patient.Phone) && c.Patient.Phone.ToLower().Contains(searchLower))
                )));
        }

        if (startDate.HasValue)
            query = query.Where(c => c.ContractDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(c => c.ContractDate <= endDate.Value);

        var totalCount = await query.CountAsync();

        var contracts = await query
            .OrderByDescending(c => c.ContractDate)
            .ThenByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var contractDtos = new List<ContractDto>();
        foreach (var contract in contracts)
        {
            contractDtos.Add(await MapToDtoAsync(contract));
        }

        return (contractDtos, totalCount);
    }

    public async Task<ContractAnalyticsDto> GetAnalyticsAsync(ContractType? type = null, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _context.Contracts
            .AsNoTracking()
            .Where(c => !c.IsDeleted);

        if (type.HasValue)
            query = query.Where(c => c.Type == type.Value);

        if (startDate.HasValue)
            query = query.Where(c => c.ContractDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(c => c.ContractDate <= endDate.Value);

        var contracts = await query.ToListAsync();

        // Определяем период
        string? period = null;
        if (startDate.HasValue && endDate.HasValue)
        {
            var daysDiff = (endDate.Value - startDate.Value).TotalDays;
            if (daysDiff <= 7)
                period = "week";
            else if (daysDiff <= 31)
                period = "month";
            else if (daysDiff <= 93)
                period = "quarter";
            else if (daysDiff <= 365)
                period = "year";
            else
                period = "custom";
        }

        // Вычисляем статистику
        var totalContracts = contracts.Count;
        var totalCourses = contracts.Sum(c => c.TotalCourses);
        var primaryCourses = contracts.Count(c => c.CourseType == CourseType.Primary);
        var repeatCourses = contracts.Count(c => c.CourseType == CourseType.Repeat);
        
        // Статистика по курсам
        var courses = contracts.Select(c => c.TotalCourses).Where(c => c > 0).OrderBy(c => c).ToList();
        
        // Средний возраст
        var ages = contracts.Where(c => c.Age.HasValue).Select(c => c.Age!.Value).ToList();
        var averageAge = ages.Any() ? (decimal?)ages.Average() : null;
        
        // Среднее количество процедур на договор
        var totalProcedures = contracts.Sum(c => 
            c.Physiotherapy + c.LaserTherapy + c.Magnetotherapy + c.LightTherapy + 
            c.Electrotherapy + c.Darsonvalization + c.Phonophoresis + c.Mechanotherapy + 
            c.Kinesiotaping + c.BiofeedbackTherapy + c.TherapeuticExercise + 
            c.TherapeuticMassage + c.ManualMassage + c.ApparatusLymphaticDrainageMassage + 
            c.LogopedicAssistanceTotal + c.LogopedicExamination + c.LogopedicSession + 
            c.LogopedicMassage + c.Observation + c.HealthStatusAssessment + 
            c.DisabilityCapabilitiesDiagnosis + c.ECG + c.SelfCareSkillsRestoration + 
            c.SocioEnvironmentalCounseling + c.PedagogicalEducation + 
            c.PsychologicalCounseling + c.PsychologicalDiagnostics + c.PsychologicalCorrection
        );
        var averageProcedures = totalContracts > 0 ? (decimal)totalProcedures / totalContracts : 0;

        var analytics = new ContractAnalyticsDto
        {
            StartDate = startDate,
            EndDate = endDate,
            Period = period,
            Summary = new ContractSummaryDto
            {
                TotalContracts = totalContracts,
                TotalCourses = totalCourses,
                PrimaryCourses = primaryCourses,
                RepeatCourses = repeatCourses,
                AverageCoursesPerContract = totalContracts > 0 ? (decimal)totalCourses / totalContracts : 0,
                MinCourses = courses.Any() ? courses.First() : 0,
                MaxCourses = courses.Any() ? courses.Last() : 0,
                MedianCourses = courses.Any() ? courses[courses.Count / 2] : 0,
                AverageAge = averageAge,
                PrimaryCoursesPercentage = totalCourses > 0 ? (decimal)primaryCourses / totalCourses * 100 : 0,
                RepeatCoursesPercentage = totalCourses > 0 ? (decimal)repeatCourses / totalCourses * 100 : 0,
                AverageProceduresPerContract = averageProcedures
            }
        };

        // Распределение по типам
        analytics.TypeDistribution = contracts
            .GroupBy(c => c.Type.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        analytics.TypeCourses = contracts
            .GroupBy(c => c.Type.ToString())
            .ToDictionary(g => g.Key, g => g.Sum(c => c.TotalCourses));

        // Динамика по дням
        analytics.DailyTrend = contracts
            .GroupBy(c => c.ContractDate.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());

        analytics.DailyCourses = contracts
            .GroupBy(c => c.ContractDate.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(c => c.TotalCourses));

        // Динамика по неделям (ISO неделя)
        analytics.WeeklyTrend = contracts
            .GroupBy(c => GetIsoWeekString(c.ContractDate))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());

        analytics.WeeklyCourses = contracts
            .GroupBy(c => GetIsoWeekString(c.ContractDate))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(c => c.TotalCourses));

        // Динамика по месяцам
        analytics.MonthlyTrend = contracts
            .GroupBy(c => c.ContractDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());

        analytics.MonthlyCourses = contracts
            .GroupBy(c => c.ContractDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(c => c.TotalCourses));

        // Динамика по кварталам
        analytics.QuarterlyTrend = contracts
            .GroupBy(c => $"{c.ContractDate.Year}-Q{GetQuarter(c.ContractDate)}")
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());

        analytics.QuarterlyCourses = contracts
            .GroupBy(c => $"{c.ContractDate.Year}-Q{GetQuarter(c.ContractDate)}")
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(c => c.TotalCourses));

        // Динамика по годам
        analytics.YearlyTrend = contracts
            .GroupBy(c => c.ContractDate.Year.ToString())
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());

        analytics.YearlyCourses = contracts
            .GroupBy(c => c.ContractDate.Year.ToString())
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Sum(c => c.TotalCourses));

        // Распределение по источникам направления
        analytics.ReferralSourceDistribution = contracts
            .GroupBy(c => c.ReferralSource.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        // Распределение по группам инвалидности
        analytics.DisabilityGroupDistribution = contracts
            .Where(c => c.DisabilityGroup.HasValue)
            .GroupBy(c => c.DisabilityGroup!.Value.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        // Распределение по полу
        analytics.GenderDistribution = contracts
            .GroupBy(c => c.Gender == Gender.Male ? "Male" : "Female")
            .ToDictionary(g => g.Key, g => g.Count());

        // Распределение по возрастам
        analytics.AgeGroupDistribution = contracts
            .Where(c => c.Age.HasValue)
            .GroupBy(c => GetAgeGroup(c.Age!.Value))
            .ToDictionary(g => g.Key, g => g.Count());

        return analytics;
    }

    private static string GetIsoWeekString(DateTime date)
    {
        var calendar = System.Globalization.CultureInfo.CurrentCulture.Calendar;
        var week = calendar.GetWeekOfYear(date, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        return $"{date.Year}-W{week:D2}";
    }

    private static int GetQuarter(DateTime date)
    {
        return (date.Month - 1) / 3 + 1;
    }

    private static string GetAgeGroup(int age)
    {
        return age switch
        {
            <= 18 => "0-18",
            <= 30 => "19-30",
            <= 50 => "31-50",
            <= 70 => "51-70",
            _ => "71+"
        };
    }

    private async Task<ContractDto> MapToDtoAsync(Contract contract)
    {
        return new ContractDto
        {
            Id = contract.Id,
            Type = contract.Type,
            Number = contract.Number,
            ReferralSource = contract.ReferralSource,
            PatientId = contract.PatientId,
            PatientName = contract.Patient != null
                ? $"{contract.Patient.LastName} {contract.Patient.FirstName} {contract.Patient.MiddleName ?? ""}".Trim()
                : null,
            FullName = contract.FullName,
            ContractNumber = contract.ContractNumber,
            ContractDate = contract.ContractDate,
            CourseType = contract.CourseType,
            Gender = contract.Gender,
            DateOfBirth = contract.DateOfBirth,
            Age = contract.Age,
            Address = contract.Address,
            PrimaryPhone = contract.PrimaryPhone,
            SecondaryPhone = contract.SecondaryPhone,
            District = contract.District,
            Okrug = contract.Okrug,
            LegalCapacity = contract.LegalCapacity,
            DisabilityGroup = contract.DisabilityGroup,
            MainDiagnosis = contract.MainDiagnosis,
            ConcomitantDiseases = contract.ConcomitantDiseases,
            CRI = contract.CRI,
            DisabilityValidityPeriod = contract.DisabilityValidityPeriod,
            SNILS = contract.SNILS,
            MobilityRestriction = contract.MobilityRestriction,
            MobilityMethod = contract.MobilityMethod,
            ClinicAddress = contract.ClinicAddress,
            ServiceActDate = contract.ServiceActDate,
            ClosingMonth = contract.ClosingMonth,
            Physiotherapy = contract.Physiotherapy,
            LaserTherapy = contract.LaserTherapy,
            Magnetotherapy = contract.Magnetotherapy,
            LightTherapy = contract.LightTherapy,
            Electrotherapy = contract.Electrotherapy,
            Darsonvalization = contract.Darsonvalization,
            Phonophoresis = contract.Phonophoresis,
            Mechanotherapy = contract.Mechanotherapy,
            Kinesiotaping = contract.Kinesiotaping,
            BiofeedbackTherapy = contract.BiofeedbackTherapy,
            TherapeuticExercise = contract.TherapeuticExercise,
            TherapeuticMassage = contract.TherapeuticMassage,
            ManualMassage = contract.ManualMassage,
            ApparatusLymphaticDrainageMassage = contract.ApparatusLymphaticDrainageMassage,
            LogopedicAssistanceTotal = contract.LogopedicAssistanceTotal,
            LogopedicExamination = contract.LogopedicExamination,
            LogopedicSession = contract.LogopedicSession,
            LogopedicMassage = contract.LogopedicMassage,
            Observation = contract.Observation,
            HealthStatusAssessment = contract.HealthStatusAssessment,
            DisabilityCapabilitiesDiagnosis = contract.DisabilityCapabilitiesDiagnosis,
            ECG = contract.ECG,
            SelfCareSkillsRestoration = contract.SelfCareSkillsRestoration,
            SocioEnvironmentalCounseling = contract.SocioEnvironmentalCounseling,
            PedagogicalEducation = contract.PedagogicalEducation,
            PsychologicalCounseling = contract.PsychologicalCounseling,
            PsychologicalDiagnostics = contract.PsychologicalDiagnostics,
            PsychologicalCorrection = contract.PsychologicalCorrection,
            TotalCourses = contract.TotalCourses,
            CreatedAt = contract.CreatedAt,
            UpdatedAt = contract.UpdatedAt
        };
    }

    private int CalculateAge(DateTime dateOfBirth)
    {
        var today = DateTime.Today;
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.Date > today.AddYears(-age)) age--;
        return age;
    }
}

