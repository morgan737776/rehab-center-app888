using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Contracts;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для импорта данных из CSV файлов
/// </summary>
public class CsvImportService
{
    private readonly RehabCenterDbContext _context;
    private readonly IPatientService _patientService;
    private readonly IContractService _contractService;
    private readonly ILogger<CsvImportService> _logger;

    public CsvImportService(
        RehabCenterDbContext context,
        IPatientService patientService,
        IContractService contractService,
        ILogger<CsvImportService> logger)
    {
        _context = context;
        _patientService = patientService;
        _contractService = contractService;
        _logger = logger;
    }

    /// <summary>
    /// Импортировать данные из CSV файла для нестационарной реабилитации детей
    /// </summary>
    public async Task<ImportResult> ImportNonStationaryChildrenDataAsync(Stream csvStream, CancellationToken cancellationToken = default)
    {
        var result = new ImportResult();
        
        try
        {
            using var reader = new StreamReader(csvStream, Encoding.UTF8);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ";",
                HasHeaderRecord = true,
                Encoding = Encoding.UTF8,
                TrimOptions = TrimOptions.Trim,
                BadDataFound = null, // Игнорируем плохие данные
                MissingFieldFound = null // Игнорируем отсутствующие поля
            };

            using var csv = new CsvReader(reader, config);
            
            // Регистрируем маппинг
            csv.Context.RegisterClassMap<NonStationaryChildrenCsvMap>();
            
            var records = csv.GetRecords<NonStationaryChildrenCsvRecord>().ToList();
            
            _logger.LogInformation("Найдено {Count} записей для импорта", records.Count);

            foreach (var record in records)
            {
                try
                {
                    // Пропускаем пустые записи
                    if (string.IsNullOrWhiteSpace(record.FullName))
                    {
                        result.Skipped++;
                        continue;
                    }

                    // Создаем или находим пациента
                    var patientId = await CreateOrFindPatientAsync(record, cancellationToken);
                    result.PatientsCreated++;

                    // Создаем договор
                    await CreateContractAsync(record, patientId, cancellationToken);
                    result.ContractsCreated++;

                    result.Processed++;
                }
                catch (Exception ex)
                {
                    result.Errors++;
                    _logger.LogError(ex, "Ошибка при обработке записи: {FullName}, {ContractNumber}", 
                        record.FullName, record.ContractNumber);
                    result.ErrorDetails.Add(new ImportError
                    {
                        RowNumber = result.Processed + result.Errors,
                        FullName = record.FullName,
                        ContractNumber = record.ContractNumber,
                        ErrorMessage = ex.Message
                    });
                }
            }

            _logger.LogInformation(
                "Импорт завершен. Обработано: {Processed}, Пациентов создано: {PatientsCreated}, " +
                "Договоров создано: {ContractsCreated}, Ошибок: {Errors}, Пропущено: {Skipped}",
                result.Processed, result.PatientsCreated, result.ContractsCreated, result.Errors, result.Skipped);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критическая ошибка при импорте CSV");
            throw;
        }
    }

    /// <summary>
    /// Импортировать одну запись из CSV (для ручного ввода по одной)
    /// </summary>
    public async Task<SingleImportResult> ImportSingleRecordAsync(NonStationaryChildrenCsvRecord record, CancellationToken cancellationToken = default)
    {
        var result = new SingleImportResult();
        
        try
        {
            // Пропускаем пустые записи
            if (string.IsNullOrWhiteSpace(record.FullName))
            {
                result.Success = false;
                result.ErrorMessage = "ФИО не может быть пустым";
                return result;
            }

            // Создаем или находим пациента
            Guid? patientId = null;
            try
            {
                patientId = await CreateOrFindPatientAsync(record, cancellationToken);
                result.PatientId = patientId;
                result.PatientCreated = patientId.HasValue;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании/поиске пациента: {FullName}", record.FullName);
                result.Success = false;
                result.ErrorMessage = $"Ошибка при создании пациента: {ex.Message}";
                if (ex.InnerException != null)
                {
                    result.ErrorMessage += $" ({ex.InnerException.Message})";
                }
                return result;
            }

            // Создаем договор
            try
            {
                await CreateContractAsync(record, patientId, cancellationToken);
                result.ContractCreated = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании договора: {FullName}, {ContractNumber}", 
                    record.FullName, record.ContractNumber);
                result.Success = false;
                result.ErrorMessage = $"Ошибка при создании договора: {ex.Message}";
                if (ex.InnerException != null)
                {
                    result.ErrorMessage += $" ({ex.InnerException.Message})";
                }
                return result;
            }

            result.Success = true;
            result.Message = $"Успешно импортирован пациент: {record.FullName}";
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критическая ошибка при импорте одной записи: {FullName}, {ContractNumber}", 
                record.FullName, record.ContractNumber);
            result.Success = false;
            result.ErrorMessage = ex.Message;
            if (ex.InnerException != null)
            {
                result.ErrorMessage += $" ({ex.InnerException.Message})";
            }
            return result;
        }
    }

    /// <summary>
    /// Создать или найти пациента
    /// </summary>
    private async Task<Guid?> CreateOrFindPatientAsync(NonStationaryChildrenCsvRecord record, CancellationToken cancellationToken)
    {
        // Парсим ФИО
        var nameParts = ParseFullName(record.FullName);
        
        // Ищем существующего пациента по СНИЛС или ФИО + дата рождения
        Patient? existingPatient = null;
        
        if (!string.IsNullOrWhiteSpace(record.SNILS))
        {
            existingPatient = await _context.Patients
                .FirstOrDefaultAsync(p => p.SNILS == record.SNILS && !p.IsDeleted, cancellationToken);
        }

        if (existingPatient == null && !string.IsNullOrWhiteSpace(record.DateOfBirth))
        {
            if (DateTime.TryParse(record.DateOfBirth, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out var dob))
            {
                existingPatient = await _context.Patients
                    .FirstOrDefaultAsync(p => 
                        p.LastName == nameParts.LastName &&
                        p.FirstName == nameParts.FirstName &&
                        p.MiddleName == nameParts.MiddleName &&
                        p.DateOfBirth.Date == dob.Date &&
                        !p.IsDeleted, cancellationToken);
            }
        }

        if (existingPatient != null)
        {
            _logger.LogDebug("Найден существующий пациент: {PatientId}, {FullName}", 
                existingPatient.Id, existingPatient.FullName);
            return existingPatient.Id;
        }

        // Создаем нового пациента
        var phone = NormalizePhone(record.Phone);
        // Если телефон пустой или невалидный, используем значение по умолчанию
        // Валидатор требует формат: ^\+?\d{10,15}$
        if (string.IsNullOrWhiteSpace(phone))
        {
            phone = "+79999999999"; // Значение по умолчанию для валидации (12 символов: +7 + 10 цифр)
        }
        // Убеждаемся, что телефон соответствует формату валидатора
        else if (!System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+?\d{10,15}$"))
        {
            // Если формат неправильный, используем значение по умолчанию
            phone = "+79999999999";
        }

        var createPatientDto = new CreatePatientDto
        {
            FirstName = !string.IsNullOrWhiteSpace(nameParts.FirstName) ? nameParts.FirstName : "Неизвестно",
            LastName = !string.IsNullOrWhiteSpace(nameParts.LastName) ? nameParts.LastName : "Неизвестно",
            MiddleName = nameParts.MiddleName,
            DateOfBirth = ParseDate(record.DateOfBirth) ?? DateTime.UtcNow.AddYears(-10),
            Gender = ParseGender(record.Gender),
            Phone = phone,
            Address = record.Address,
            SNILS = NormalizeSNILS(record.SNILS),
            DisabilityGroup = ParseDisabilityGroup(record.DisabilityGroup),
            GuardianFullName = record.GuardianFullName,
            GuardianPhone = NormalizePhone(record.Phone) ?? phone,
            MedicalHistory = BuildMedicalHistory(record)
        };

        var patient = await _patientService.CreateAsync(createPatientDto);
        return patient.Id;
    }

    /// <summary>
    /// Создать договор
    /// </summary>
    private async Task CreateContractAsync(NonStationaryChildrenCsvRecord record, Guid? patientId, CancellationToken cancellationToken)
    {
        // Убеждаемся, что ContractNumber не пустой
        var contractNumber = record.ContractNumber;
        if (string.IsNullOrWhiteSpace(contractNumber))
        {
            contractNumber = record.Number?.ToString() ?? Guid.NewGuid().ToString();
        }

        // Убеждаемся, что ContractDate не пустой
        var contractDate = ParseDate(record.ContractDate) ?? DateTime.UtcNow;

        var createContractDto = new CreateContractDto
        {
            Type = ContractType.OutpatientChildren, // Нестационар дети
            Number = record.Number,
            ReferralSource = ParseReferralSource(record.ReferralSource),
            PatientId = patientId,
            FullName = record.FullName ?? "Неизвестно",
            ContractNumber = contractNumber,
            ContractDate = contractDate,
            CourseType = ParseCourseType(record.RepeatCourse),
            Gender = ParseGender(record.Gender),
            DateOfBirth = ParseDate(record.DateOfBirth) ?? DateTime.UtcNow.AddYears(-10),
            Age = record.Age,
            Address = record.Address,
            PrimaryPhone = NormalizePhone(record.Phone),
            District = record.District,
            Okrug = record.Okrug,
            LegalCapacity = record.DisabilityGroup == "да" ? "Дееспособен" : null,
            DisabilityGroup = ParseDisabilityGroup(record.DisabilityGroup),
            MainDiagnosis = record.MainDiagnosis,
            ConcomitantDiseases = record.ConcomitantDiseases,
            CRI = record.CRI,
            DisabilityValidityPeriod = ParseDate(record.DisabilityValidityPeriod),
            SNILS = NormalizeSNILS(record.SNILS),
            MobilityRestriction = record.MobilityRestriction,
            MobilityMethod = ParseMobilityMethod(record.MobilityMethod),
            ClinicAddress = record.ClinicAddress,
            ServiceActDate = ParseDate(record.ServiceActDate),
            ClosingMonth = record.ClosingMonth,
            // Процедуры
            Physiotherapy = ParseInt(record.Physiotherapy) ?? 0,
            Mechanotherapy = ParseInt(record.Mechanotherapy) ?? 0,
            TherapeuticExercise = ParseInt(record.TherapeuticExercise) ?? 0,
            TherapeuticMassage = ParseInt(record.TherapeuticMassage) ?? 0,
            LogopedicAssistanceTotal = ParseInt(record.LogopedicAssistance) ?? 0,
            Observation = ParseInt(record.Observation) ?? 0,
            HealthStatusAssessment = ParseInt(record.HealthStatusAssessment) ?? 0,
            SelfCareSkillsRestoration = ParseInt(record.SelfCareSkillsRestoration) ?? 0,
            SocioEnvironmentalCounseling = ParseInt(record.SocioPedagogicalCounseling) ?? 0,
            PedagogicalEducation = ParseInt(record.PedagogicalEducation) ?? 0,
            PsychologicalCounseling = ParseInt(record.PsychologicalCounseling) ?? 0,
            PsychologicalDiagnostics = ParseInt(record.PsychologicalDiagnostics) ?? 0,
            PsychologicalCorrection = ParseInt(record.PsychologicalCorrection) ?? 0,
            TotalCourses = ParseInt(record.Total) ?? 0
        };

        await _contractService.CreateContractAsync(createContractDto);
    }

    #region Parsing Helpers

    private (string FirstName, string LastName, string? MiddleName) ParseFullName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return ("Неизвестно", "Неизвестно", null);

        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length == 0)
            return ("Неизвестно", "Неизвестно", null);
        
        if (parts.Length == 1)
            return (parts[0], parts[0], null); // Если только одно слово, используем его и для имени и для фамилии
        
        if (parts.Length == 2)
            return (parts[1], parts[0], null); // Фамилия Имя
        
        // parts.Length >= 3: Фамилия Имя Отчество
        return (parts[1], parts[0], string.Join(" ", parts.Skip(2)));
    }

    private DateTime? ParseDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return null;

        // Пробуем разные форматы
        var formats = new[]
        {
            "dd.MM.yyyy",
            "dd/MM/yyyy",
            "yyyy-MM-dd",
            "dd.M.yyyy",
            "d.M.yyyy"
        };

        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(dateStr.Trim(), format, CultureInfo.GetCultureInfo("ru-RU"), 
                DateTimeStyles.None, out var date))
            {
                return date;
            }
        }

        // Пробуем общий парсинг
        if (DateTime.TryParse(dateStr, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out var parsedDate))
        {
            return parsedDate;
        }

        return null;
    }

    private Gender ParseGender(string? gender)
    {
        if (string.IsNullOrWhiteSpace(gender))
            return Gender.Other;

        var normalized = gender.Trim().ToLower();
        return normalized switch
        {
            var s when s == "м" || s == "мужской" || s == "male" || s == "m" => Gender.Male,
            var s when s == "ж" || s == "женский" || s == "female" || s == "f" => Gender.Female,
            _ => Gender.Other
        };
    }

    private DisabilityGroup? ParseDisabilityGroup(string? group)
    {
        if (string.IsNullOrWhiteSpace(group) || group.Trim().ToLower() == "нет" || group.Trim() == "-")
            return DisabilityGroup.None;

        var normalized = group.Trim().ToLower();
        return normalized switch
        {
            var s when s == "1" || s == "первая" || s == "группа 1" => DisabilityGroup.GroupI,
            var s when s == "2" || s == "вторая" || s == "группа 2" => DisabilityGroup.GroupII,
            var s when s == "3" || s == "третья" || s == "группа 3" => DisabilityGroup.GroupIII,
            var s when s == "ри" || s == "ребенок-инвалид" => DisabilityGroup.Child,
            _ => DisabilityGroup.None
        };
    }

    private ReferralSource ParseReferralSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return ReferralSource.MGCR; // По умолчанию МГЦР

        var normalized = source.Trim().ToLower();
        return normalized switch
        {
            var s when s.Contains("мгцр") => ReferralSource.MGCR,
            var s when s.Contains("кцрм") || s.Contains("кцмр") => ReferralSource.KCMR,
            var s when s.Contains("лз") => ReferralSource.LZ,
            var s when s.Contains("квота") || s.Contains("повторно по квоте") => ReferralSource.ByQuota,
            var s when s.Contains("самообращение") => ReferralSource.MGCR, // Самообращение -> МГЦР
            _ => ReferralSource.MGCR
        };
    }

    private CourseType ParseCourseType(string? courseType)
    {
        if (string.IsNullOrWhiteSpace(courseType))
            return CourseType.Primary;

        var normalized = courseType.Trim().ToLower();
        // Если значение "1", это повторный курс
        if (normalized == "1" || normalized.Contains("повтор"))
            return CourseType.Repeat;
        
        return CourseType.Primary;
    }

    private MobilityMethod ParseMobilityMethod(string? method)
    {
        if (string.IsNullOrWhiteSpace(method))
            return MobilityMethod.Independent;

        var normalized = method.Trim().ToLower();
        return normalized switch
        {
            var s when s.Contains("самостоятельно") || s.Contains("самост") => MobilityMethod.Independent,
            var s when s.Contains("кресло-коляска") || s.Contains("коляска") => MobilityMethod.Wheelchair,
            var s when s.Contains("ходунки") => MobilityMethod.Walker,
            var s when s.Contains("трость") => MobilityMethod.Cane,
            _ => MobilityMethod.Independent
        };
    }

    private int? ParseInt(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        if (int.TryParse(value.Trim(), out var result))
            return result;

        return 0;
    }

    private string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        // Удаляем все нецифровые символы кроме +
        var normalized = new string(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());
        
        // Если номер начинается с 8, заменяем на +7
        if (normalized.StartsWith("8") && normalized.Length >= 10)
        {
            normalized = "+7" + normalized.Substring(1);
        }
        // Если номер начинается с 7 и нет +, добавляем +
        else if (normalized.StartsWith("7") && !normalized.StartsWith("+7") && normalized.Length >= 10)
        {
            normalized = "+" + normalized;
        }
        // Если номер не начинается с + и имеет 10 цифр, добавляем +7
        else if (!normalized.StartsWith("+") && normalized.Length == 10 && char.IsDigit(normalized[0]))
        {
            normalized = "+7" + normalized;
        }

        // Проверяем, что номер соответствует формату валидатора ^\+?\d{10,15}$
        var digitsOnly = new string(normalized.Where(char.IsDigit).ToArray());
        if (digitsOnly.Length < 10 || digitsOnly.Length > 15)
        {
            return null; // Невалидный номер
        }

        // Убеждаемся, что номер начинается с + (если не начинается, добавляем)
        if (!normalized.StartsWith("+") && digitsOnly.Length >= 10)
        {
            normalized = "+" + digitsOnly;
        }

        return normalized;
    }

    private string? NormalizeSNILS(string? snils)
    {
        if (string.IsNullOrWhiteSpace(snils))
            return null;

        // Удаляем все нецифровые символы
        var normalized = new string(snils.Where(char.IsDigit).ToArray());
        
        // Валидатор требует 11 цифр без форматирования
        if (normalized.Length == 11)
        {
            return normalized; // Возвращаем только цифры для валидации
        }

        // Если не 11 цифр, возвращаем null (валидатор пропустит пустое значение)
        return null;
    }

    private string? BuildMedicalHistory(NonStationaryChildrenCsvRecord record)
    {
        var history = new StringBuilder();
        
        if (!string.IsNullOrWhiteSpace(record.MainDiagnosis))
        {
            history.AppendLine($"Основной диагноз: {record.MainDiagnosis}");
        }
        
        if (!string.IsNullOrWhiteSpace(record.ConcomitantDiseases))
        {
            history.AppendLine($"Сопутствующие заболевания: {record.ConcomitantDiseases}");
        }
        
        if (!string.IsNullOrWhiteSpace(record.MobilityRestriction))
        {
            history.AppendLine($"Ограничение в передвижении (ИПРА): {record.MobilityRestriction}");
        }
        
        if (!string.IsNullOrWhiteSpace(record.ClinicAddress))
        {
            history.AppendLine($"Поликлиника прикрепления: {record.ClinicAddress}");
        }

        return history.Length > 0 ? history.ToString() : null;
    }

    #endregion
}

/// <summary>
/// Результат импорта
/// </summary>
public class ImportResult
{
    public int Processed { get; set; }
    public int PatientsCreated { get; set; }
    public int ContractsCreated { get; set; }
    public int Errors { get; set; }
    public int Skipped { get; set; }
    public List<ImportError> ErrorDetails { get; set; } = new();
}

/// <summary>
/// Ошибка импорта
/// </summary>
public class ImportError
{
    public int RowNumber { get; set; }
    public string? FullName { get; set; }
    public string? ContractNumber { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Результат импорта одной записи
/// </summary>
public class SingleImportResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid? PatientId { get; set; }
    public bool PatientCreated { get; set; }
    public bool ContractCreated { get; set; }
}

/// <summary>
/// Запись из CSV для нестационарной реабилитации детей
/// </summary>
public class NonStationaryChildrenCsvRecord
{
    public string? RehabilitationType { get; set; } // Вид реаб-ции
    public int? Number { get; set; } // №
    public int? CardNumber { get; set; } // № карты
    public string? FullName { get; set; } // ФИО
    public string? GuardianFullName { get; set; } // ФИО законного представителя
    public string? Phone { get; set; } // Телефон
    public string? ContractNumber { get; set; } // № договора
    public string? ContractDate { get; set; } // Дата договора
    public string? RepeatCourse { get; set; } // Повторный курс
    public string? Gender { get; set; } // Пол
    public string? DateOfBirth { get; set; } // Дата рождения
    public int? Age { get; set; } // Возраст
    public string? Address { get; set; } // Адрес проживания
    public string? Okrug { get; set; } // Округ
    public string? DisabilityGroup { get; set; } // Гр. инвалидности
    public string? DisabilityValidityPeriod { get; set; } // Срок действия инвалидности
    public string? SNILS { get; set; } // СНИЛС
    public string? MainDiagnosis { get; set; } // Основной диагноз и сопутствующие заболевания
    public string? MobilityRestriction { get; set; } // Степень ограничения в передвижении (ИПРА)
    public string? MobilityMethod { get; set; } // Передвигается
    public string? ClinicAddress { get; set; } // Адрес и номер поликлиники
    public string? CRI { get; set; } // ЦРГ - целевая реабилитационная группа
    public string? ReferralSource { get; set; } // Самообращение, КЦРМ, МГЦР, повторно по квоте
    public string? ServiceActDate { get; set; } // Дата акта оказанных услуг
    public string? ClosingMonth { get; set; } // Месяц закрытия
    public string? Physiotherapy { get; set; } // физиотерапия
    public string? Mechanotherapy { get; set; } // механотерапия
    public string? TherapeuticExercise { get; set; } // лечебная физкультура
    public string? TherapeuticMassage { get; set; } // лечебный массаж
    public string? LogopedicAssistance { get; set; } // логопедическая помощь
    public string? Observation { get; set; } // наблюдение
    public string? HealthStatusAssessment { get; set; } // оценка изменения состояния здоровья
    public string? SelfCareSkillsRestoration { get; set; } // обучение самообслуживанию
    public string? SocioPedagogicalCounseling { get; set; } // соц-пед консультирование
    public string? PedagogicalEducation { get; set; } // пед просвещение
    public string? PsychologicalCounseling { get; set; } // псих консультирование
    public string? PsychologicalDiagnostics { get; set; } // псих диагностика
    public string? PsychologicalCorrection { get; set; } // псих коррекция
    public string? Total { get; set; } // ИТОГО
    public string? ConcomitantDiseases { get; set; } // Сопутствующие заболевания (извлекается из MainDiagnosis)
    public string? District { get; set; } // Район (можно извлечь из адреса)
}

/// <summary>
/// Маппинг CSV колонок на свойства записи
/// </summary>
public sealed class NonStationaryChildrenCsvMap : ClassMap<NonStationaryChildrenCsvRecord>
{
    public NonStationaryChildrenCsvMap()
    {
        // Используем индексы колонок (начиная с 0) для надежности
        Map(m => m.RehabilitationType).Index(0);
        Map(m => m.Number).Index(1).TypeConverterOption.NullValues("");
        Map(m => m.CardNumber).Index(2).TypeConverterOption.NullValues("");
        Map(m => m.FullName).Index(3);
        Map(m => m.GuardianFullName).Index(4);
        Map(m => m.Phone).Index(5);
        Map(m => m.ContractNumber).Index(6);
        Map(m => m.ContractDate).Index(7);
        Map(m => m.RepeatCourse).Index(8);
        Map(m => m.Gender).Index(9);
        Map(m => m.DateOfBirth).Index(10);
        Map(m => m.Age).Index(11).TypeConverterOption.NullValues("");
        Map(m => m.Address).Index(12);
        Map(m => m.Okrug).Index(13);
        Map(m => m.DisabilityGroup).Index(14);
        Map(m => m.DisabilityValidityPeriod).Index(15);
        Map(m => m.SNILS).Index(16);
        Map(m => m.MainDiagnosis).Index(17);
        Map(m => m.MobilityRestriction).Index(18);
        Map(m => m.MobilityMethod).Index(19);
        Map(m => m.ClinicAddress).Index(20);
        Map(m => m.CRI).Index(21);
        Map(m => m.ReferralSource).Index(22);
        Map(m => m.ServiceActDate).Index(25);
        Map(m => m.ClosingMonth).Index(26);
        Map(m => m.Physiotherapy).Index(27).TypeConverterOption.NullValues("");
        Map(m => m.Mechanotherapy).Index(28).TypeConverterOption.NullValues("");
        Map(m => m.TherapeuticExercise).Index(32).TypeConverterOption.NullValues("");
        Map(m => m.TherapeuticMassage).Index(33).TypeConverterOption.NullValues("");
        Map(m => m.LogopedicAssistance).Index(35).TypeConverterOption.NullValues("");
        Map(m => m.Observation).Index(36).TypeConverterOption.NullValues("");
        Map(m => m.HealthStatusAssessment).Index(37).TypeConverterOption.NullValues("");
        Map(m => m.SelfCareSkillsRestoration).Index(40).TypeConverterOption.NullValues("");
        Map(m => m.SocioPedagogicalCounseling).Index(42).TypeConverterOption.NullValues("");
        Map(m => m.PedagogicalEducation).Index(44).TypeConverterOption.NullValues("");
        Map(m => m.PsychologicalCounseling).Index(45).TypeConverterOption.NullValues("");
        Map(m => m.PsychologicalDiagnostics).Index(46).TypeConverterOption.NullValues("");
        Map(m => m.PsychologicalCorrection).Index(47).TypeConverterOption.NullValues("");
        Map(m => m.Total).Index(48).TypeConverterOption.NullValues("");
    }
}

