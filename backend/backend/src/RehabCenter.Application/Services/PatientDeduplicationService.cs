using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для дедупликации пациентов (MDM - Master Data Management)
/// </summary>
public class PatientDeduplicationService : IPatientDeduplicationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientDeduplicationService> _logger;

    public PatientDeduplicationService(
        RehabCenterDbContext context,
        ILogger<PatientDeduplicationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Найти потенциальные дубликаты пациента
    /// </summary>
    public async Task<List<PatientMatch>> FindPotentialDuplicatesAsync(
        string lastName,
        string firstName,
        string? middleName = null,
        DateTime? dateOfBirth = null,
        string? snils = null,
        string? passportSeries = null,
        string? passportNumber = null,
        double similarityThreshold = 0.85,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Поиск потенциальных дубликатов для пациента: {LastName} {FirstName} {MiddleName}",
            lastName, firstName, middleName);

        var matches = new List<PatientMatch>();

        // Базовый запрос - исключаем удаленных пациентов
        var query = _context.Patients
            .Where(p => !p.IsDeleted)
            .AsQueryable();

        // Фильтрация по точным совпадениям (высокий приоритет)
        var exactMatches = new List<Patient>();

        // 1. Поиск по СНИЛС (точное совпадение)
        if (!string.IsNullOrWhiteSpace(snils))
        {
            var snilsMatches = await query
                .Where(p => p.SNILS != null && p.SNILS == snils)
                .ToListAsync(cancellationToken);
            exactMatches.AddRange(snilsMatches);
        }

        // 2. Поиск по паспорту (точное совпадение)
        if (!string.IsNullOrWhiteSpace(passportSeries) && !string.IsNullOrWhiteSpace(passportNumber))
        {
            var passportMatches = await query
                .Where(p => p.PassportSeries == passportSeries && p.PassportNumber == passportNumber)
                .ToListAsync(cancellationToken);
            exactMatches.AddRange(passportMatches);
        }

        // 3. Поиск по ФИО и дате рождения (нечеткое совпадение)
        var nameMatches = await query
            .Where(p => p.LastName != null && p.FirstName != null)
            .ToListAsync(cancellationToken);

        // Вычисляем схожесть для каждого пациента
        foreach (var patient in nameMatches.Concat(exactMatches).Distinct())
        {
            var fieldScores = new Dictionary<string, double>();
            double totalScore = 0;
            int fieldCount = 0;

            // Сравнение фамилии
            if (!string.IsNullOrWhiteSpace(patient.LastName) && !string.IsNullOrWhiteSpace(lastName))
            {
                var lastNameScore = CalculateSimilarity(
                    NormalizeString(patient.LastName),
                    NormalizeString(lastName));
                fieldScores["LastName"] = lastNameScore;
                totalScore += lastNameScore;
                fieldCount++;
            }

            // Сравнение имени
            if (!string.IsNullOrWhiteSpace(patient.FirstName) && !string.IsNullOrWhiteSpace(firstName))
            {
                var firstNameScore = CalculateSimilarity(
                    NormalizeString(patient.FirstName),
                    NormalizeString(firstName));
                fieldScores["FirstName"] = firstNameScore;
                totalScore += firstNameScore;
                fieldCount++;
            }

            // Сравнение отчества
            if (!string.IsNullOrWhiteSpace(patient.MiddleName) && !string.IsNullOrWhiteSpace(middleName))
            {
                var middleNameScore = CalculateSimilarity(
                    NormalizeString(patient.MiddleName),
                    NormalizeString(middleName));
                fieldScores["MiddleName"] = middleNameScore;
                totalScore += middleNameScore;
                fieldCount++;
            }
            else if (string.IsNullOrWhiteSpace(patient.MiddleName) && string.IsNullOrWhiteSpace(middleName))
            {
                // Оба отчества отсутствуют - считаем как совпадение
                fieldScores["MiddleName"] = 1.0;
                totalScore += 1.0;
                fieldCount++;
            }

            // Сравнение даты рождения
            if (patient.DateOfBirth != default(DateTime) && dateOfBirth.HasValue)
            {
                var dobScore = patient.DateOfBirth.Date == dateOfBirth.Value.Date ? 1.0 : 0.0;
                fieldScores["DateOfBirth"] = dobScore;
                totalScore += dobScore;
                fieldCount++;
            }

            // Сравнение СНИЛС
            if (!string.IsNullOrWhiteSpace(patient.SNILS) && !string.IsNullOrWhiteSpace(snils))
            {
                var snilsScore = patient.SNILS == snils ? 1.0 : 0.0;
                fieldScores["SNILS"] = snilsScore;
                totalScore += snilsScore;
                fieldCount++;
            }

            // Сравнение паспорта
            if (!string.IsNullOrWhiteSpace(patient.PassportSeries) && !string.IsNullOrWhiteSpace(passportSeries) &&
                !string.IsNullOrWhiteSpace(patient.PassportNumber) && !string.IsNullOrWhiteSpace(passportNumber))
            {
                var passportScore = (patient.PassportSeries == passportSeries &&
                                    patient.PassportNumber == passportNumber) ? 1.0 : 0.0;
                fieldScores["Passport"] = passportScore;
                totalScore += passportScore;
                fieldCount++;
            }

            // Вычисляем общий score
            var similarityScore = fieldCount > 0 ? totalScore / fieldCount : 0.0;

            // Если есть точное совпадение по СНИЛС или паспорту, повышаем score
            if ((!string.IsNullOrWhiteSpace(snils) && patient.SNILS == snils) ||
                (!string.IsNullOrWhiteSpace(passportSeries) && !string.IsNullOrWhiteSpace(passportNumber) &&
                 patient.PassportSeries == passportSeries && patient.PassportNumber == passportNumber))
            {
                similarityScore = Math.Max(similarityScore, 0.95); // Минимум 95% для точных совпадений
            }

            // Добавляем в результаты, если превышает порог
            if (similarityScore >= similarityThreshold)
            {
                matches.Add(new PatientMatch
                {
                    PatientId = patient.Id,
                    LastName = patient.LastName ?? string.Empty,
                    FirstName = patient.FirstName ?? string.Empty,
                    MiddleName = patient.MiddleName,
                    DateOfBirth = patient.DateOfBirth,
                    SNILS = patient.SNILS,
                    SimilarityScore = similarityScore,
                    FieldScores = fieldScores
                });
            }
        }

        // Сортируем по убыванию схожести
        matches = matches
            .OrderByDescending(m => m.SimilarityScore)
            .ToList();

        _logger.LogInformation(
            "Найдено {Count} потенциальных дубликатов для пациента {LastName} {FirstName}",
            matches.Count, lastName, firstName);

        return matches;
    }

    /// <summary>
    /// Создать тикет конфликта данных
    /// </summary>
    public async Task<DataConflictTicket> CreateConflictTicketAsync(
        Guid patientId,
        Guid conflictingPatientId,
        string conflictType,
        Dictionary<string, object> conflictingFields,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Создание тикета конфликта для пациентов {PatientId} и {ConflictingPatientId}, тип: {ConflictType}",
            patientId, conflictingPatientId, conflictType);

        // Проверяем, что пациенты существуют
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);
        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {patientId} not found");

        var conflictingPatient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == conflictingPatientId && !p.IsDeleted, cancellationToken);
        if (conflictingPatient == null)
            throw new KeyNotFoundException($"Patient with ID {conflictingPatientId} not found");

        // Проверяем, нет ли уже открытого тикета для этой пары
        var existingTicket = await _context.DataConflictTickets
            .FirstOrDefaultAsync(t =>
                t.PatientId == patientId &&
                t.ConflictingPatientId == conflictingPatientId &&
                t.Status == "Pending" &&
                !t.IsDeleted,
                cancellationToken);

        if (existingTicket != null)
        {
            _logger.LogWarning(
                "Тикет конфликта уже существует для пациентов {PatientId} и {ConflictingPatientId}",
                patientId, conflictingPatientId);
            return existingTicket;
        }

        // Создаем новый тикет
        var ticket = new DataConflictTicket
        {
            PatientId = patientId,
            ConflictingPatientId = conflictingPatientId,
            ConflictType = conflictType,
            ConflictingFields = JsonSerializer.Serialize(conflictingFields),
            Status = "Pending"
        };

        _context.DataConflictTickets.Add(ticket);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Тикет конфликта создан: {TicketId}",
            ticket.Id);

        return ticket;
    }

    /// <summary>
    /// Объединить пациентов
    /// </summary>
    public async Task<bool> MergePatientsAsync(
        Guid sourcePatientId,
        Guid targetPatientId,
        MergeStrategy strategy,
        Guid mergedBy,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Объединение пациентов: {SourcePatientId} -> {TargetPatientId}, стратегия: {Strategy}",
            sourcePatientId, targetPatientId, strategy);

        // Проверяем, что пациенты существуют
        var sourcePatient = await _context.Patients
            .Include(p => p.Diagnoses)
            .Include(p => p.Medications)
            .Include(p => p.Appointments)
            .Include(p => p.RehabilitationCourses)
            .FirstOrDefaultAsync(p => p.Id == sourcePatientId && !p.IsDeleted, cancellationToken);
        if (sourcePatient == null)
            throw new KeyNotFoundException($"Source patient with ID {sourcePatientId} not found");

        var targetPatient = await _context.Patients
            .Include(p => p.Diagnoses)
            .Include(p => p.Medications)
            .Include(p => p.Appointments)
            .Include(p => p.RehabilitationCourses)
            .FirstOrDefaultAsync(p => p.Id == targetPatientId && !p.IsDeleted, cancellationToken);
        if (targetPatient == null)
            throw new KeyNotFoundException($"Target patient with ID {targetPatientId} not found");

        // Проверяем, что пациенты не были уже объединены
        if (IsPatientMerged(sourcePatient) || IsPatientMerged(targetPatient))
        {
            _logger.LogWarning(
                "Один из пациентов уже был объединен: {SourcePatientId} или {TargetPatientId}",
                sourcePatientId, targetPatientId);
            return false;
        }

        // Применяем стратегию слияния
        switch (strategy)
        {
            case MergeStrategy.ExternalWins:
                await MergeWithExternalWinsAsync(sourcePatient, targetPatient, mergedBy, reason, cancellationToken);
                break;
            case MergeStrategy.SmartMerge:
                await SmartMergeAsync(sourcePatient, targetPatient, mergedBy, reason, cancellationToken);
                break;
            case MergeStrategy.ManualReview:
                // Для ручного разбора создаем тикет
                await CreateConflictTicketAsync(
                    sourcePatientId,
                    targetPatientId,
                    "Duplicate",
                    new Dictionary<string, object>
                    {
                        ["SourcePatient"] = new { sourcePatient.LastName, sourcePatient.FirstName },
                        ["TargetPatient"] = new { targetPatient.LastName, targetPatient.FirstName }
                    },
                    cancellationToken);
                return false; // Не объединяем, требуется ручной разбор
            default:
                throw new ArgumentException($"Unknown merge strategy: {strategy}");
        }

        // Обновляем историю слияний
        UpdateMergeHistory(sourcePatient, targetPatient, mergedBy, reason);
        UpdateMergeHistory(targetPatient, sourcePatient, mergedBy, reason, isTarget: true);

        // Переносим связи от source к target
        await TransferRelationshipsAsync(sourcePatient, targetPatient, cancellationToken);

        // Помечаем source пациента как удаленного (мягкое удаление)
        sourcePatient.IsDeleted = true;
        sourcePatient.DeletedAt = DateTime.UtcNow;

        // Обновляем все открытые тикеты конфликтов
        var tickets = await _context.DataConflictTickets
            .Where(t => (t.PatientId == sourcePatientId || t.ConflictingPatientId == sourcePatientId) &&
                       t.Status == "Pending" && !t.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var ticket in tickets)
        {
            ticket.Status = "Merged";
            ticket.ResolvedBy = mergedBy;
            ticket.ResolvedAt = DateTime.UtcNow;
            ticket.ResolutionStrategy = strategy.ToString();
            ticket.ResolutionNotes = $"Пациенты объединены: {sourcePatientId} -> {targetPatientId}. {reason}";
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Пациенты успешно объединены: {SourcePatientId} -> {TargetPatientId}",
            sourcePatientId, targetPatientId);

        return true;
    }

    /// <summary>
    /// Получить все тикеты конфликтов для пациента
    /// </summary>
    public async Task<List<DataConflictTicket>> GetConflictTicketsAsync(
        Guid patientId,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DataConflictTickets
            .Where(t => (t.PatientId == patientId || t.ConflictingPatientId == patientId) &&
                       !t.IsDeleted)
            .Include(t => t.Patient)
            .Include(t => t.ConflictingPatient)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(t => t.Status == status);
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    #region Private Methods

    /// <summary>
    /// Вычисление схожести строк (Levenshtein Distance)
    /// </summary>
    private double CalculateSimilarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2))
            return 1.0;

        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2))
            return 0.0;

        if (s1.Equals(s2, StringComparison.OrdinalIgnoreCase))
            return 1.0;

        var distance = LevenshteinDistance(s1, s2);
        var maxLength = Math.Max(s1.Length, s2.Length);
        return 1.0 - (double)distance / maxLength;
    }

    /// <summary>
    /// Вычисление расстояния Левенштейна
    /// </summary>
    private int LevenshteinDistance(string s1, string s2)
    {
        if (s1.Length == 0) return s2.Length;
        if (s2.Length == 0) return s1.Length;

        var matrix = new int[s1.Length + 1, s2.Length + 1];

        for (int i = 0; i <= s1.Length; i++)
            matrix[i, 0] = i;

        for (int j = 0; j <= s2.Length; j++)
            matrix[0, j] = j;

        for (int i = 1; i <= s1.Length; i++)
        {
            for (int j = 1; j <= s2.Length; j++)
            {
                var cost = s1[i - 1] == s2[j - 1] ? 0 : 1;
                matrix[i, j] = Math.Min(
                    Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1),
                    matrix[i - 1, j - 1] + cost);
            }
        }

        return matrix[s1.Length, s2.Length];
    }

    /// <summary>
    /// Нормализация строки для сравнения
    /// </summary>
    private string NormalizeString(string str)
    {
        if (string.IsNullOrWhiteSpace(str))
            return string.Empty;

        return str.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Проверка, был ли пациент объединен
    /// </summary>
    private bool IsPatientMerged(Patient patient)
    {
        if (string.IsNullOrWhiteSpace(patient.MergeHistory))
            return false;

        try
        {
            var history = JsonSerializer.Deserialize<JsonElement>(patient.MergeHistory);
            if (history.TryGetProperty("mergedInto", out _))
                return true;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Ошибка при парсинге MergeHistory для пациента {PatientId}", patient.Id);
        }

        return false;
    }

    /// <summary>
    /// Слияние с приоритетом внешних данных (ЭМК)
    /// </summary>
    private async Task MergeWithExternalWinsAsync(
        Patient source,
        Patient target,
        Guid mergedBy,
        string? reason,
        CancellationToken cancellationToken)
    {
        // Если target синхронизирован с ЭМК, его данные имеют приоритет
        if (target.IsEMKSynced)
        {
            _logger.LogInformation(
                "Применение стратегии ExternalWins: данные target пациента {TargetId} имеют приоритет (синхронизирован с ЭМК)",
                target.Id);
            return; // Данные target уже актуальны
        }

        // Если source синхронизирован с ЭМК, переносим его данные в target
        if (source.IsEMKSynced)
        {
            _logger.LogInformation(
                "Применение стратегии ExternalWins: данные source пациента {SourceId} переносятся в target (синхронизирован с ЭМК)",
                source.Id);

            // Переносим ключевые поля из source в target
            if (!string.IsNullOrWhiteSpace(source.ExternalEMKId))
                target.ExternalEMKId = source.ExternalEMKId;

            if (source.LastSyncedWithEMK.HasValue)
                target.LastSyncedWithEMK = source.LastSyncedWithEMK;

            target.IsEMKSynced = source.IsEMKSynced;

            // Переносим медицинские данные, если они более полные
            if (string.IsNullOrWhiteSpace(target.MedicalHistory) && !string.IsNullOrWhiteSpace(source.MedicalHistory))
                target.MedicalHistory = source.MedicalHistory;

            if (string.IsNullOrWhiteSpace(target.Allergies) && !string.IsNullOrWhiteSpace(source.Allergies))
                target.Allergies = source.Allergies;

            if (string.IsNullOrWhiteSpace(target.Contraindications) && !string.IsNullOrWhiteSpace(source.Contraindications))
                target.Contraindications = source.Contraindications;
        }
    }

    /// <summary>
    /// Умное слияние (сохранение всех уникальных данных)
    /// </summary>
    private async Task SmartMergeAsync(
        Patient source,
        Patient target,
        Guid mergedBy,
        string? reason,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Применение стратегии SmartMerge для пациентов {SourceId} и {TargetId}",
            source.Id, target.Id);

        // Объединяем данные, сохраняя наиболее полные значения
        if (string.IsNullOrWhiteSpace(target.MedicalHistory) && !string.IsNullOrWhiteSpace(source.MedicalHistory))
            target.MedicalHistory = source.MedicalHistory;

        if (string.IsNullOrWhiteSpace(target.Allergies) && !string.IsNullOrWhiteSpace(source.Allergies))
            target.Allergies = source.Allergies;

        if (string.IsNullOrWhiteSpace(target.Contraindications) && !string.IsNullOrWhiteSpace(source.Contraindications))
            target.Contraindications = source.Contraindications;

        if (string.IsNullOrWhiteSpace(target.ChronicDiseases) && !string.IsNullOrWhiteSpace(source.ChronicDiseases))
            target.ChronicDiseases = source.ChronicDiseases;

        if (string.IsNullOrWhiteSpace(target.CurrentMedications) && !string.IsNullOrWhiteSpace(source.CurrentMedications))
            target.CurrentMedications = source.CurrentMedications;

        // Если у source есть ExternalEMKId, а у target нет - переносим
        if (string.IsNullOrWhiteSpace(target.ExternalEMKId) && !string.IsNullOrWhiteSpace(source.ExternalEMKId))
        {
            target.ExternalEMKId = source.ExternalEMKId;
            target.IsEMKSynced = source.IsEMKSynced;
            target.LastSyncedWithEMK = source.LastSyncedWithEMK;
        }

        // Объединяем диагнозы (добавляем уникальные)
        var targetDiagnosisCodes = target.Diagnoses
            .Where(d => !d.IsDeleted)
            .Select(d => d.ICD10Code)
            .ToHashSet();

        foreach (var diagnosis in source.Diagnoses.Where(d => !d.IsDeleted))
        {
            if (!targetDiagnosisCodes.Contains(diagnosis.ICD10Code))
            {
                diagnosis.PatientId = target.Id;
                targetDiagnosisCodes.Add(diagnosis.ICD10Code);
            }
        }
    }

    /// <summary>
    /// Обновление истории слияний
    /// </summary>
    private void UpdateMergeHistory(
        Patient patient,
        Patient otherPatient,
        Guid mergedBy,
        string? reason,
        bool isTarget = false)
    {
        try
        {
            var history = string.IsNullOrWhiteSpace(patient.MergeHistory)
                ? new Dictionary<string, object>()
                : JsonSerializer.Deserialize<Dictionary<string, object>>(patient.MergeHistory) ?? new Dictionary<string, object>();

            if (isTarget)
            {
                // Для target пациента - добавляем информацию о том, что в него объединили
                if (!history.ContainsKey("mergedFrom"))
                    history["mergedFrom"] = new List<object>();

                var mergedFrom = history["mergedFrom"] as List<object> ?? new List<object>();
                mergedFrom.Add(new
                {
                    patientId = otherPatient.Id,
                    mergedAt = DateTime.UtcNow,
                    mergedBy = mergedBy,
                    reason = reason ?? "Автоматическое слияние"
                });
                history["mergedFrom"] = mergedFrom;
            }
            else
            {
                // Для source пациента - указываем, что он был объединен в другого
                history["mergedInto"] = new
                {
                    patientId = otherPatient.Id,
                    mergedAt = DateTime.UtcNow,
                    mergedBy = mergedBy,
                    reason = reason ?? "Автоматическое слияние"
                };
            }

            patient.MergeHistory = JsonSerializer.Serialize(history);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex,
                "Ошибка при обновлении MergeHistory для пациента {PatientId}",
                patient.Id);
        }
    }

    /// <summary>
    /// Перенос связей от source к target пациенту
    /// </summary>
    private async Task TransferRelationshipsAsync(
        Patient source,
        Patient target,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Перенос связей от пациента {SourceId} к пациенту {TargetId}",
            source.Id, target.Id);

        // Переносим назначения
        foreach (var appointment in source.Appointments.Where(a => !a.IsDeleted))
        {
            appointment.PatientId = target.Id;
        }

        // Переносим курсы реабилитации
        foreach (var course in source.RehabilitationCourses.Where(c => !c.IsDeleted))
        {
            course.PatientId = target.Id;
        }

        // Переносим диагнозы (если еще не перенесены в SmartMerge)
        foreach (var diagnosis in source.Diagnoses.Where(d => !d.IsDeleted))
        {
            if (diagnosis.PatientId == source.Id)
            {
                diagnosis.PatientId = target.Id;
            }
        }

        // Переносим лекарства
        foreach (var medication in source.Medications.Where(m => !m.IsDeleted))
        {
            medication.PatientId = target.Id;
        }

        // Переносим случаи обслуживания (Encounters)
        var encounters = await _context.Encounters
            .Where(e => e.PatientId == source.Id && !e.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var encounter in encounters)
        {
            encounter.PatientId = target.Id;
        }

        _logger.LogInformation(
            "Связи успешно перенесены от пациента {SourceId} к пациенту {TargetId}",
            source.Id, target.Id);
    }

    #endregion
}

