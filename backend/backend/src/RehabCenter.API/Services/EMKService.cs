using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;
using RehabCenter.Application.Services.Interfaces;
using Hangfire;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для синхронизации с внешней системой ЭМК (ЕГИСЗ)
/// Использует EGISZService для работы с API ЕГИСЗ
/// МОДЕРНИЗАЦИЯ: Асинхронная обработка через Hangfire для отказоустойчивости
/// </summary>
public class EMKService : IEMKService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<EMKService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMapsService? _mapsService;
    private readonly IEGISZService? _egiszService;
    private readonly IIntegrationLogService? _integrationLogService;
    private readonly IPatientDeduplicationService? _deduplicationService;

    public EMKService(
        RehabCenterDbContext context,
        ILogger<EMKService> logger,
        IHttpClientFactory httpClientFactory,
        IMapsService? mapsService = null,
        IEGISZService? egiszService = null,
        IIntegrationLogService? integrationLogService = null,
        IPatientDeduplicationService? deduplicationService = null)
    {
        _context = context;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _mapsService = mapsService;
        _egiszService = egiszService;
        _integrationLogService = integrationLogService;
        _deduplicationService = deduplicationService;
    }

    public async Task<Patient?> SyncPatientFromEMKAsync(string externalEMKId, CancellationToken cancellationToken = default)
    {
        // ⭐ МОДЕРНИЗАЦИЯ: Асинхронная обработка через Hangfire для отказоустойчивости
        // Вместо синхронного вызова API ЕГИСЗ, ставим задачу в очередь
        var logId = Guid.Empty;
        if (_integrationLogService != null)
        {
            logId = await _integrationLogService.LogRequestAsync(
                "EMK",
                "SyncPatient",
                "Outbound",
                externalId: externalEMKId,
                metadata: "{\"async\": true}",
                cancellationToken: cancellationToken);
        }

        // Ставим задачу в Hangfire для асинхронной обработки
        var jobId = BackgroundJob.Enqueue(() => SyncPatientFromEMKInternalAsync(externalEMKId, logId));

        if (_integrationLogService != null && logId != Guid.Empty)
        {
            await _integrationLogService.LogResponseAsync(
                logId,
                "Pending",
                backgroundJobId: jobId,
                cancellationToken: cancellationToken);
        }

        // Возвращаем существующего пациента, если он есть, иначе null (синхронизация в процессе)
        var existingPatient = await _context.Patients
            .FirstOrDefaultAsync(p => p.ExternalEMKId == externalEMKId, cancellationToken);

        return existingPatient;
    }

    /// <summary>
    /// Внутренний метод для синхронизации пациента (вызывается Hangfire)
    /// </summary>
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 5, 10, 30 })]
    public async Task SyncPatientFromEMKInternalAsync(string externalEMKId, Guid logId)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            // Проверяем, не синхронизирован ли уже пациент
            var existingPatient = await _context.Patients
                .FirstOrDefaultAsync(p => p.ExternalEMKId == externalEMKId);

            // Получаем данные из ЭМК
            var patientData = await GetPatientDataFromEMKAsync(externalEMKId);
            if (patientData == null)
            {
                stopwatch.Stop();
                if (_integrationLogService != null && logId != Guid.Empty)
                {
                    await _integrationLogService.LogResponseAsync(
                        logId,
                        "Failed",
                        errorMessage: "Patient data not found in EMK",
                        durationMs: stopwatch.ElapsedMilliseconds);
                }
                return;
            }

            if (existingPatient != null)
            {
                // Обновляем данные из ЭМК
                await UpdatePatientFromEMKDataAsync(existingPatient, patientData);
                stopwatch.Stop();
                if (_integrationLogService != null && logId != Guid.Empty)
                {
                    await _integrationLogService.LogResponseAsync(
                        logId,
                        "Success",
                        httpStatusCode: 200,
                        durationMs: stopwatch.ElapsedMilliseconds);
                }
                return;
            }

            // Геокодируем адрес, если он есть
            if (!string.IsNullOrEmpty(patientData.Address) && _mapsService != null)
            {
                try
                {
                    var geocodeResult = await _mapsService.GeocodeAsync(patientData.Address);
                    if (geocodeResult != null)
                    {
                        patientData.AddressLatitude = geocodeResult.Latitude;
                        patientData.AddressLongitude = geocodeResult.Longitude;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Ошибка геокодирования адреса для пациента {EMKId}", externalEMKId);
                }
            }

            // МОДУЛЬ 3: Проверка на дубликаты перед созданием нового пациента
            List<PatientMatch>? duplicates = null;
            if (existingPatient == null && _deduplicationService != null)
            {
                duplicates = await _deduplicationService.FindPotentialDuplicatesAsync(
                    patientData.LastName,
                    patientData.FirstName,
                    patientData.MiddleName,
                    patientData.DateOfBirth,
                    patientData.SNILS,
                    patientData.PassportSeries,
                    patientData.PassportNumber,
                    similarityThreshold: 0.85);

                if (duplicates.Any())
                {
                    _logger.LogWarning(
                        "Обнаружены потенциальные дубликаты для пациента из ЭМК {EMKId}: найдено {Count} совпадений",
                        externalEMKId, duplicates.Count);

                    // Если есть точное совпадение (score >= 0.95), используем существующего пациента
                    var exactMatch = duplicates.FirstOrDefault(d => d.SimilarityScore >= 0.95);
                    if (exactMatch != null)
                    {
                        _logger.LogWarning(
                            "Обнаружено точное совпадение (score: {Score}) для пациента из ЭМК {EMKId} с существующим пациентом {ExistingPatientId}. Обновляем существующего.",
                            exactMatch.SimilarityScore, externalEMKId, exactMatch.PatientId);

                        existingPatient = await _context.Patients
                            .FirstOrDefaultAsync(p => p.Id == exactMatch.PatientId);
                    }
                }
            }

            // Создаем или обновляем пациента
            var patient = existingPatient ?? new Patient();

            patient.ExternalEMKId = patientData.ExternalEMKId;
            patient.LastName = patientData.LastName;
            patient.FirstName = patientData.FirstName;
            patient.MiddleName = patientData.MiddleName;
            patient.DateOfBirth = DateTimeHelper.ToUtc(patientData.DateOfBirth);
            patient.Gender = Enum.TryParse<Gender>(patientData.Gender, out var gender) ? gender : Gender.Other;
            patient.SNILS = patientData.SNILS;
            patient.MedicalPolicy = patientData.MedicalPolicy;
            patient.PassportSeries = patientData.PassportSeries;
            patient.PassportNumber = patientData.PassportNumber;
            patient.Address = patientData.Address;
            patient.AddressLatitude = patientData.AddressLatitude;
            patient.AddressLongitude = patientData.AddressLongitude;
            patient.Phone = patientData.Phone;
            patient.Email = patientData.Email;
            patient.MedicalHistory = patientData.MedicalHistory;
            patient.Allergies = patientData.Allergies;
            patient.Contraindications = patientData.Contraindications;
            patient.ChronicDiseases = patientData.ChronicDiseases;
            patient.CurrentMedications = patientData.CurrentMedications;
            patient.BloodType = patientData.BloodType;
            patient.Height = patientData.Height;
            patient.Weight = patientData.Weight;
            patient.IsEMKSynced = true;
            patient.LastSyncedWithEMK = DateTime.UtcNow;

            if (existingPatient == null)
            {
                _context.Patients.Add(patient);
            }

            await _context.SaveChangesAsync();

            // МОДУЛЬ 3: Создаем тикеты конфликтов для дубликатов (после создания пациента)
            if (duplicates != null && duplicates.Any() && _deduplicationService != null && existingPatient == null)
            {
                // Создаем тикеты только для не точных совпадений (score < 0.95)
                var nonExactDuplicates = duplicates.Where(d => d.SimilarityScore < 0.95).Take(5);
                
                foreach (var duplicate in nonExactDuplicates)
                {
                    try
                    {
                        var conflictingFields = new Dictionary<string, object>
                        {
                            ["EMKPatient"] = new
                            {
                                PatientId = patient.Id,
                                ExternalEMKId = patientData.ExternalEMKId,
                                LastName = patientData.LastName,
                                FirstName = patientData.FirstName,
                                MiddleName = patientData.MiddleName,
                                DateOfBirth = patientData.DateOfBirth,
                                SNILS = patientData.SNILS,
                                Passport = $"{patientData.PassportSeries} {patientData.PassportNumber}"
                            },
                            ["ExistingPatient"] = new
                            {
                                PatientId = duplicate.PatientId,
                                LastName = duplicate.LastName,
                                FirstName = duplicate.FirstName,
                                MiddleName = duplicate.MiddleName,
                                DateOfBirth = duplicate.DateOfBirth,
                                SNILS = duplicate.SNILS
                            },
                            ["SimilarityScore"] = duplicate.SimilarityScore,
                            ["FieldScores"] = duplicate.FieldScores
                        };

                        await _deduplicationService.CreateConflictTicketAsync(
                            patient.Id,
                            duplicate.PatientId,
                            "Duplicate",
                            conflictingFields,
                            CancellationToken.None);

                        _logger.LogInformation(
                            "Создан тикет конфликта для дубликата: новый пациент {NewPatientId} из ЭМК {EMKId}, существующий пациент {ExistingPatientId}",
                            patient.Id, externalEMKId, duplicate.PatientId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Ошибка при создании тикета конфликта для дубликата: новый пациент {NewPatientId}, существующий {ExistingPatientId}",
                            patient.Id, duplicate.PatientId);
                    }
                }
            }

            // Синхронизируем диагнозы
            if (patientData.Diagnoses.Any())
            {
                await SyncDiagnosesAsync(patient.Id, patientData.Diagnoses, CancellationToken.None);
            }

            // Синхронизируем лекарства
            if (patientData.Medications.Any())
            {
                await SyncMedicationsAsync(patient.Id, patientData.Medications);
            }

            stopwatch.Stop();
            if (_integrationLogService != null && logId != Guid.Empty)
            {
                await _integrationLogService.LogResponseAsync(
                    logId,
                    "Success",
                    httpStatusCode: 200,
                    durationMs: stopwatch.ElapsedMilliseconds);
            }

            _logger.LogInformation(
                "Successfully synced patient from EMK {EMKId} in {DurationMs}ms",
                externalEMKId, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Ошибка синхронизации пациента из ЭМК {EMKId}", externalEMKId);

            if (_integrationLogService != null && logId != Guid.Empty)
            {
                await _integrationLogService.LogResponseAsync(
                    logId,
                    "Failed",
                    httpStatusCode: 500,
                    errorMessage: ex.Message,
                    errorStackTrace: ex.StackTrace,
                    durationMs: stopwatch.ElapsedMilliseconds);
            }

            throw; // Hangfire автоматически повторит при ошибке
        }
    }

    public async Task<List<PatientSearchResult>> SearchPatientsInEMKAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: В продакшене здесь должен быть реальный запрос к API ЕГИСЗ
            // Пока возвращаем результаты из нашей БД + имитируем поиск в ЭМК

            var localPatients = await _context.Patients
                .Where(p => !p.IsDeleted && (
                    p.LastName.Contains(searchTerm) ||
                    p.FirstName.Contains(searchTerm) ||
                    p.SNILS != null && p.SNILS.Contains(searchTerm) ||
                    p.Phone != null && p.Phone.Contains(searchTerm)))
                .Select(p => new PatientSearchResult
                {
                    ExternalEMKId = p.ExternalEMKId ?? p.Id.ToString(),
                    LastName = p.LastName,
                    FirstName = p.FirstName,
                    MiddleName = p.MiddleName,
                    DateOfBirth = p.DateOfBirth,
                    SNILS = p.SNILS,
                    Address = p.Address,
                    Phone = p.Phone,
                    IsSynced = p.IsEMKSynced,
                    LocalPatientId = p.Id
                })
                .Take(50)
                .ToListAsync(cancellationToken);

            // TODO: Добавить запрос к внешнему API ЕГИСЗ и объединить результаты

            return localPatients;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка поиска пациентов в ЭМК: {SearchTerm}", searchTerm);
            throw;
        }
    }

    public async Task<bool> SyncVisitToEMKAsync(Guid visitId, CancellationToken cancellationToken = default)
    {
        try
        {
            var visit = await _context.MobileVisits
                .Include(v => v.Patient)
                .Include(v => v.MobileBrigade)
                .Include(v => v.VisitServices)
                    .ThenInclude(vs => vs.Service)
                .FirstOrDefaultAsync(v => v.Id == visitId && !v.IsDeleted, cancellationToken);

            if (visit == null || visit.Patient == null)
                return false;

            // TODO: В продакшене здесь должен быть реальный запрос к API ЕГИСЗ
            // Отправляем данные о визите в ЭМК
            _logger.LogInformation("Синхронизация визита {VisitId} с ЭМК для пациента {PatientId}", visitId, visit.PatientId);

            // Обновляем флаг синхронизации
            visit.Patient.LastSyncedWithEMK = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка синхронизации визита {VisitId} с ЭМК", visitId);
            return false;
        }
    }

    public async Task<bool> SyncVisitReportToEMKAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        try
        {
            var report = await _context.VisitReports
                .Include(r => r.Visit)
                    .ThenInclude(v => v!.Patient)
                .FirstOrDefaultAsync(r => r.Id == reportId && !r.IsDeleted, cancellationToken);

            if (report == null || report.Visit == null)
                return false;

            // TODO: В продакшене здесь должен быть реальный запрос к API ЕГИСЗ
            _logger.LogInformation("Синхронизация отчета {ReportId} с ЭМК", reportId);

            report.SyncedToEMK = true;
            report.SyncedToEMKDate = DateTime.UtcNow;
            report.EMKSyncError = null;

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка синхронизации отчета {ReportId} с ЭМК", reportId);
            return false;
        }
    }

    public async Task<EMKPatientData?> GetPatientDataFromEMKAsync(string externalEMKId, CancellationToken cancellationToken = default)
    {
        try
        {
            // Сначала проверяем локальную БД
            var localPatient = await _context.Patients
                .Include(p => p.Diagnoses)
                .Include(p => p.Medications)
                .FirstOrDefaultAsync(p => p.ExternalEMKId == externalEMKId && !p.IsDeleted, cancellationToken);

            if (localPatient != null)
            {
                return new EMKPatientData
                {
                    ExternalEMKId = localPatient.ExternalEMKId ?? localPatient.Id.ToString(),
                    LastName = localPatient.LastName,
                    FirstName = localPatient.FirstName,
                    MiddleName = localPatient.MiddleName,
                    DateOfBirth = localPatient.DateOfBirth,
                    Gender = localPatient.Gender.ToString(),
                    SNILS = localPatient.SNILS,
                    MedicalPolicy = localPatient.MedicalPolicy,
                    PassportSeries = localPatient.PassportSeries,
                    PassportNumber = localPatient.PassportNumber,
                    Address = localPatient.Address,
                    AddressLatitude = localPatient.AddressLatitude,
                    AddressLongitude = localPatient.AddressLongitude,
                    Phone = localPatient.Phone,
                    Email = localPatient.Email,
                    MedicalHistory = localPatient.MedicalHistory,
                    Allergies = localPatient.Allergies,
                    Contraindications = localPatient.Contraindications,
                    ChronicDiseases = localPatient.ChronicDiseases,
                    CurrentMedications = localPatient.CurrentMedications,
                    BloodType = localPatient.BloodType,
                    Height = localPatient.Height,
                    Weight = localPatient.Weight,
                    Diagnoses = localPatient.Diagnoses.Select(d => new EMKDiagnosis
                    {
                        Code = d.ICD10Code,
                        Name = d.ICD10Description ?? d.Notes ?? "",
                        Date = d.DiagnosisDate,
                        Description = d.Notes
                    }).ToList(),
                    Medications = localPatient.Medications.Select(m => new EMKMedication
                    {
                        Name = m.Name,
                        Dosage = m.Dosage,
                        Frequency = m.Frequency,
                        StartDate = m.StartDate,
                        EndDate = m.EndDate
                    }).ToList()
                };
            }

            // Если пациента нет в БД, делаем запрос к API ЕГИСЗ
            if (_egiszService != null)
            {
                _logger.LogInformation("Запрос данных пациента из ЕГИСЗ для ЭМК {EMKId}", externalEMKId);
                
                // Проверяем согласие пациента
                var hasConsent = await _egiszService.CheckPatientConsentAsync(externalEMKId, cancellationToken);
                if (!hasConsent)
                {
                    _logger.LogWarning("Пациент {EMKId} не дал согласие на обработку персональных данных", externalEMKId);
                    return null;
                }

                var egiszData = await _egiszService.GetPatientDataAsync(externalEMKId, cancellationToken);
                if (egiszData != null)
                {
                    // Преобразуем данные из ЕГИСЗ в формат EMKPatientData
                    var diagnoses = await _egiszService.GetPatientDiagnosesAsync(externalEMKId, cancellationToken);
                    var medications = await _egiszService.GetPatientMedicationsAsync(externalEMKId, cancellationToken);

                    return new EMKPatientData
                    {
                        ExternalEMKId = egiszData.ExternalEMKId,
                        LastName = egiszData.LastName,
                        FirstName = egiszData.FirstName,
                        MiddleName = egiszData.MiddleName,
                        DateOfBirth = egiszData.DateOfBirth,
                        Gender = egiszData.Gender,
                        SNILS = egiszData.SNILS,
                        MedicalPolicy = egiszData.MedicalPolicy,
                        PassportSeries = egiszData.PassportSeries,
                        PassportNumber = egiszData.PassportNumber,
                        Address = egiszData.Address,
                        AddressLatitude = egiszData.AddressLatitude,
                        AddressLongitude = egiszData.AddressLongitude,
                        Phone = egiszData.Phone,
                        Email = egiszData.Email,
                        MedicalHistory = egiszData.MedicalHistory,
                        Allergies = egiszData.Allergies,
                        Contraindications = egiszData.Contraindications,
                        ChronicDiseases = egiszData.ChronicDiseases,
                        CurrentMedications = egiszData.CurrentMedications,
                        BloodType = egiszData.BloodType,
                        Height = egiszData.Height.HasValue ? Convert.ToDouble(egiszData.Height.Value) : (double?)null,
                        Weight = egiszData.Weight.HasValue ? Convert.ToDouble(egiszData.Weight.Value) : (double?)null,
                        Diagnoses = diagnoses.Select(d => new EMKDiagnosis
                        {
                            Code = d.ICD10Code,
                            Name = d.Description,
                            Date = d.DiagnosisDate,
                            Description = d.Notes
                        }).ToList(),
                        Medications = medications.Select(m => new EMKMedication
                        {
                            Name = m.MedicationName,
                            Dosage = m.Dosage,
                            Frequency = m.Frequency,
                            StartDate = m.StartDate,
                            EndDate = m.EndDate
                        }).ToList()
                    };
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка получения данных пациента из ЭМК {EMKId}", externalEMKId);
            return null;
        }
    }

    private async Task UpdatePatientFromEMKDataAsync(Patient patient, EMKPatientData emkData, CancellationToken cancellationToken = default)
    {
        patient.LastName = emkData.LastName;
        patient.FirstName = emkData.FirstName;
        patient.MiddleName = emkData.MiddleName;
        patient.DateOfBirth = DateTimeHelper.ToUtc(emkData.DateOfBirth);
        patient.Gender = Enum.TryParse<Gender>(emkData.Gender, out var gender) ? gender : patient.Gender;
        patient.SNILS = emkData.SNILS ?? patient.SNILS;
        patient.MedicalPolicy = emkData.MedicalPolicy ?? patient.MedicalPolicy;
        patient.Address = emkData.Address ?? patient.Address;
        patient.AddressLatitude = emkData.AddressLatitude ?? patient.AddressLatitude;
        patient.AddressLongitude = emkData.AddressLongitude ?? patient.AddressLongitude;
        patient.Phone = emkData.Phone ?? patient.Phone;
        patient.Email = emkData.Email ?? patient.Email;
        patient.MedicalHistory = emkData.MedicalHistory ?? patient.MedicalHistory;
        patient.Allergies = emkData.Allergies ?? patient.Allergies;
        patient.Contraindications = emkData.Contraindications ?? patient.Contraindications;
        patient.ChronicDiseases = emkData.ChronicDiseases ?? patient.ChronicDiseases;
        patient.CurrentMedications = emkData.CurrentMedications ?? patient.CurrentMedications;
        patient.BloodType = emkData.BloodType ?? patient.BloodType;
        patient.Height = emkData.Height ?? patient.Height;
        patient.Weight = emkData.Weight ?? patient.Weight;
        patient.IsEMKSynced = true;
        patient.LastSyncedWithEMK = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task SyncDiagnosesAsync(Guid patientId, List<EMKDiagnosis> diagnoses, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .Include(p => p.Diagnoses)
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient == null)
            return;

        // Если есть EGISZService, синхронизируем из ЕГИСЗ
        if (_egiszService != null && !string.IsNullOrEmpty(patient.ExternalEMKId))
        {
            await _egiszService.SyncDiagnosesAsync(patientId, patient.ExternalEMKId, cancellationToken);
            return;
        }

        // Иначе синхронизируем из предоставленных данных
        foreach (var diagnosis in diagnoses)
        {
            var existingDiagnosis = patient.Diagnoses
                .FirstOrDefault(d => d.ICD10Code == diagnosis.Code);

            if (existingDiagnosis == null)
            {
                var newDiagnosis = new Diagnosis
                {
                    PatientId = patientId,
                    ICD10Code = diagnosis.Code,
                    ICD10Description = diagnosis.Name,
                    DiagnosisDate = diagnosis.Date ?? DateTime.UtcNow,
                    Notes = diagnosis.Description,
                    CreatedAt = DateTime.UtcNow
                };
                patient.Diagnoses.Add(newDiagnosis);
            }
            else
            {
                existingDiagnosis.ICD10Description = diagnosis.Name;
                existingDiagnosis.Notes = diagnosis.Description;
                existingDiagnosis.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task SyncMedicationsAsync(Guid patientId, List<EMKMedication> medications, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .Include(p => p.Medications)
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient == null)
            return;

        // Если есть EGISZService, синхронизируем из ЕГИСЗ
        if (_egiszService != null && !string.IsNullOrEmpty(patient.ExternalEMKId))
        {
            await _egiszService.SyncMedicationsAsync(patientId, patient.ExternalEMKId, cancellationToken);
            return;
        }

        // Иначе синхронизируем из предоставленных данных
        foreach (var medication in medications)
        {
            var existingMedication = patient.Medications
                .FirstOrDefault(m => m.Name == medication.Name && 
                    m.StartDate == medication.StartDate);

            if (existingMedication == null)
            {
                var newMedication = new Medication
                {
                    PatientId = patientId,
                    Name = medication.Name,
                    Dosage = medication.Dosage,
                    Frequency = medication.Frequency,
                    StartDate = medication.StartDate,
                    EndDate = medication.EndDate,
                    IsActive = medication.EndDate == null || medication.EndDate > DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                patient.Medications.Add(newMedication);
            }
            else
            {
                existingMedication.Dosage = medication.Dosage;
                existingMedication.Frequency = medication.Frequency;
                existingMedication.EndDate = medication.EndDate;
                existingMedication.IsActive = medication.EndDate == null || medication.EndDate > DateTime.UtcNow;
                existingMedication.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}


