using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using System.Net.Http.Json;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с API ЕГИСЗ
/// </summary>
public class EGISZService : IEGISZService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<EGISZService> _logger;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    private readonly IUserActivityService? _userActivityService;
    private readonly IServiceScopeFactory _scopeFactory;

    private const string CachePrefix = "egisz_";
    private const int CacheExpirationMinutes = 30;

    public EGISZService(
        IHttpClientFactory httpClientFactory,
        ILogger<EGISZService> logger,
        IMemoryCache cache,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        IUserActivityService? userActivityService = null)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _cache = cache;
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _userActivityService = userActivityService;
    }

    /// <summary>
    /// Получить базовый URL ЕГИСЗ API из конфигурации
    /// </summary>
    private string GetEGISZBaseUrl()
    {
        return _configuration["EGISZ:BaseUrl"] ?? "https://api.egisz.example.com/v1";
    }

    /// <summary>
    /// Получить токен доступа для ЕГИСЗ API
    /// </summary>
    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        // TODO: Реализовать получение токена через OAuth2 или другой механизм аутентификации
        // В продакшене это должно быть реальное получение токена
        var token = _configuration["EGISZ:ApiKey"] ?? "demo-token";
        
        // Логируем запрос токена
        await LogAuditAsync("egisz.token.request", "Запрос токена доступа к ЕГИСЗ", cancellationToken);
        
        return token;
    }

    /// <summary>
    /// Создать HTTP клиент с настройками для ЕГИСЗ
    /// </summary>
    private HttpClient CreateHttpClient()
    {
        var client = _httpClientFactory.CreateClient("EGISZ");
        client.Timeout = TimeSpan.FromSeconds(30); // Таймаут 30 секунд
        client.DefaultRequestHeaders.Add("User-Agent", "RehabCenter-Manager/1.0");
        return client;
    }

    /// <summary>
    /// Выполнить запрос к API ЕГИСЗ с обработкой ошибок и таймаутов
    /// </summary>
    private async Task<T?> ExecuteRequestAsync<T>(
        string endpoint,
        string method = "GET",
        object? body = null,
        CancellationToken cancellationToken = default) where T : class
    {
        var cacheKey = $"{CachePrefix}{endpoint}_{method}_{(body?.GetHashCode() ?? 0)}";
        
        // Проверяем кэш
        if (_cache.TryGetValue(cacheKey, out T? cachedValue))
        {
            _logger.LogInformation("Данные из кэша для {Endpoint}", endpoint);
            return cachedValue;
        }

        var startTime = DateTime.UtcNow;
        var client = CreateHttpClient();
        
        try
        {
            var token = await GetAccessTokenAsync(cancellationToken);
            client.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var url = $"{GetEGISZBaseUrl()}/{endpoint.TrimStart('/')}";
            
            HttpResponseMessage response;
            
            if (method == "GET")
            {
                response = await client.GetAsync(url, cancellationToken);
            }
            else if (method == "POST")
            {
                response = await client.PostAsJsonAsync(url, body, cancellationToken);
            }
            else
            {
                throw new NotSupportedException($"Метод {method} не поддерживается");
            }

            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<T>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                // Сохраняем в кэш
                if (result != null)
                {
                    _cache.Set(cacheKey, result, TimeSpan.FromMinutes(CacheExpirationMinutes));
                }

                // Логируем успешный запрос
                await LogAuditAsync(
                    "egisz.request.success",
                    $"Успешный запрос к {endpoint}. Длительность: {duration:F0}ms",
                    cancellationToken,
                    entityType: "EGISZ",
                    entityId: endpoint);

                _logger.LogInformation(
                    "Успешный запрос к ЕГИСЗ {Endpoint} за {Duration}ms",
                    endpoint,
                    duration);

                return result;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                
                // Логируем ошибку
                await LogAuditAsync(
                    "egisz.request.error",
                    $"Ошибка запроса к {endpoint}: {response.StatusCode}. {errorContent}",
                    cancellationToken,
                    entityType: "EGISZ",
                    entityId: endpoint);

                _logger.LogWarning(
                    "Ошибка запроса к ЕГИСЗ {Endpoint}: {StatusCode} - {Content}",
                    endpoint,
                    response.StatusCode,
                    errorContent);

                return null;
            }
        }
        catch (TaskCanceledException ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            await LogAuditAsync(
                "egisz.request.timeout",
                $"Таймаут запроса к {endpoint} после {duration:F0}ms",
                cancellationToken,
                entityType: "EGISZ",
                entityId: endpoint);

            _logger.LogError(ex, "Таймаут запроса к ЕГИСЗ {Endpoint} после {Duration}ms", endpoint, duration);
            return null;
        }
        catch (HttpRequestException ex)
        {
            await LogAuditAsync(
                "egisz.request.network_error",
                $"Сетевая ошибка при запросе к {endpoint}: {ex.Message}",
                cancellationToken,
                entityType: "EGISZ",
                entityId: endpoint);

            _logger.LogError(ex, "Сетевая ошибка при запросе к ЕГИСЗ {Endpoint}", endpoint);
            return null;
        }
        catch (Exception ex)
        {
            await LogAuditAsync(
                "egisz.request.exception",
                $"Исключение при запросе к {endpoint}: {ex.Message}",
                cancellationToken,
                entityType: "EGISZ",
                entityId: endpoint);

            _logger.LogError(ex, "Ошибка при запросе к ЕГИСЗ {Endpoint}", endpoint);
            return null;
        }
    }

    public async Task<EGISZPatientData?> GetPatientDataAsync(string externalEMKId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalEMKId))
            throw new ArgumentException("ID ЭМК не может быть пустым", nameof(externalEMKId));

        _logger.LogInformation("Запрос данных пациента из ЕГИСЗ для ЭМК {EMKId}", externalEMKId);

        // В продакшене здесь должен быть реальный запрос к API ЕГИСЗ
        // Пока возвращаем заглушку для разработки
        var endpoint = $"patients/{externalEMKId}";
        
        // TODO: В продакшене заменить на реальный запрос
        // var result = await ExecuteRequestAsync<EGISZPatientData>(endpoint, cancellationToken: cancellationToken);
        
        // Временная заглушка для разработки
        await Task.Delay(100, cancellationToken); // Имитация сетевого запроса
        
        _logger.LogWarning(
            "Используется заглушка для запроса данных пациента из ЕГИСЗ. ЭМК: {EMKId}",
            externalEMKId);

        // TODO: Удалить заглушку после реализации реального API
        return null;
    }

    public async Task<List<EGISZDiagnosis>> GetPatientDiagnosesAsync(string externalEMKId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalEMKId))
            throw new ArgumentException("ID ЭМК не может быть пустым", nameof(externalEMKId));

        _logger.LogInformation("Запрос диагнозов пациента из ЕГИСЗ для ЭМК {EMKId}", externalEMKId);

        var endpoint = $"patients/{externalEMKId}/diagnoses";
        var result = await ExecuteRequestAsync<List<EGISZDiagnosis>>(endpoint, cancellationToken: cancellationToken);

        return result ?? new List<EGISZDiagnosis>();
    }

    public async Task<List<EGISZMedication>> GetPatientMedicationsAsync(string externalEMKId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalEMKId))
            throw new ArgumentException("ID ЭМК не может быть пустым", nameof(externalEMKId));

        _logger.LogInformation("Запрос лекарств пациента из ЕГИСЗ для ЭМК {EMKId}", externalEMKId);

        var endpoint = $"patients/{externalEMKId}/medications";
        var result = await ExecuteRequestAsync<List<EGISZMedication>>(endpoint, cancellationToken: cancellationToken);

        return result ?? new List<EGISZMedication>();
    }

    public async Task<bool> CheckPatientConsentAsync(string externalEMKId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalEMKId))
            throw new ArgumentException("ID ЭМК не может быть пустым", nameof(externalEMKId));

        _logger.LogInformation("Проверка согласия пациента из ЕГИСЗ для ЭМК {EMKId}", externalEMKId);

        var endpoint = $"patients/{externalEMKId}/consent";
        var result = await ExecuteRequestAsync<Dictionary<string, object>>(endpoint, cancellationToken: cancellationToken);

        if (result != null && result.TryGetValue("hasConsent", out var consentValue))
        {
            return consentValue?.ToString()?.ToLower() == "true" || 
                   (consentValue is bool hasConsent && hasConsent);
        }

        return false;
    }

    public async Task SyncDiagnosesAsync(Guid patientId, string externalEMKId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Синхронизация диагнозов для пациента {PatientId} из ЕГИСЗ {EMKId}", patientId, externalEMKId);

        var diagnoses = await GetPatientDiagnosesAsync(externalEMKId, cancellationToken);

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>();

        var patient = await context.Patients
            .Include(p => p.Diagnoses)
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient == null)
        {
            _logger.LogWarning("Пациент {PatientId} не найден для синхронизации диагнозов", patientId);
            return;
        }

        int addedCount = 0;
        int updatedCount = 0;

        // Оптимизация batch операций: собираем новые диагнозы и добавляем через AddRange
        var newDiagnoses = new List<Diagnosis>();
        
        foreach (var egiszDiagnosis in diagnoses)
        {
            var existingDiagnosis = patient.Diagnoses
                .FirstOrDefault(d => d.ICD10Code == egiszDiagnosis.ICD10Code && 
                    d.DiagnosisDate.Date == egiszDiagnosis.DiagnosisDate.Date);

            if (existingDiagnosis == null)
            {
                // Собираем новые диагнозы для batch операции
                newDiagnoses.Add(new Diagnosis
                {
                    PatientId = patientId,
                    ICD10Code = egiszDiagnosis.ICD10Code,
                    ICD10Description = egiszDiagnosis.Description,
                    DiagnosisType = egiszDiagnosis.IsPrimary ? "Основной" : "Сопутствующий",
                    DiagnosisDate = egiszDiagnosis.DiagnosisDate,
                    Notes = egiszDiagnosis.Notes ?? $"{egiszDiagnosis.DoctorName} - {egiszDiagnosis.MedicalOrganization}",
                    CreatedAt = DateTime.UtcNow
                });
                addedCount++;
            }
            else
            {
                // Обновляем существующий диагноз
                existingDiagnosis.ICD10Description = egiszDiagnosis.Description;
                existingDiagnosis.Notes = egiszDiagnosis.Notes ?? existingDiagnosis.Notes;
                existingDiagnosis.DiagnosisType = egiszDiagnosis.IsPrimary ? "Основной" : existingDiagnosis.DiagnosisType;
                existingDiagnosis.UpdatedAt = DateTime.UtcNow;
                updatedCount++;
            }
        }

        // Batch операция: добавляем все новые диагнозы одним вызовом
        if (newDiagnoses.Any())
        {
            context.Diagnoses.AddRange(newDiagnoses);
        }

        await context.SaveChangesAsync(cancellationToken);

        await LogAuditAsync(
            "egisz.diagnoses.sync",
            $"Синхронизировано {diagnoses.Count} диагнозов для пациента {patientId} (добавлено: {addedCount}, обновлено: {updatedCount})",
            cancellationToken,
            entityType: "Patient",
            entityId: patientId.ToString());

        _logger.LogInformation(
            "Синхронизировано {Count} диагнозов для пациента {PatientId} (добавлено: {Added}, обновлено: {Updated})",
            diagnoses.Count,
            patientId,
            addedCount,
            updatedCount);
    }

    public async Task SyncMedicationsAsync(Guid patientId, string externalEMKId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Синхронизация лекарств для пациента {PatientId} из ЕГИСЗ {EMKId}", patientId, externalEMKId);

        var medications = await GetPatientMedicationsAsync(externalEMKId, cancellationToken);

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RehabCenter.Infrastructure.Data.RehabCenterDbContext>();

        var patient = await context.Patients
            .Include(p => p.Medications)
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient == null)
        {
            _logger.LogWarning("Пациент {PatientId} не найден для синхронизации лекарств", patientId);
            return;
        }

        int addedCount = 0;
        int updatedCount = 0;

        // Оптимизация batch операций: собираем новые лекарства и добавляем через AddRange
        var newMedications = new List<Medication>();
        
        foreach (var egiszMedication in medications)
        {
            // Ищем по названию и дате начала (если есть)
            var existingMedication = patient.Medications
                .FirstOrDefault(m => m.Name == egiszMedication.MedicationName && 
                    (egiszMedication.StartDate == null || m.StartDate == egiszMedication.StartDate));

            if (existingMedication == null)
            {
                // Собираем новые лекарства для batch операции
                newMedications.Add(new Medication
                {
                    PatientId = patientId,
                    Name = egiszMedication.MedicationName,
                    Dosage = egiszMedication.Dosage,
                    Frequency = egiszMedication.Frequency,
                    Route = egiszMedication.Route,
                    StartDate = egiszMedication.StartDate,
                    EndDate = egiszMedication.EndDate,
                    IsActive = egiszMedication.IsActive,
                    PrescribedBy = egiszMedication.PrescribingDoctor,
                    Notes = egiszMedication.Notes,
                    CreatedAt = DateTime.UtcNow
                });
                addedCount++;
            }
            else
            {
                // Обновляем существующее лекарство
                existingMedication.Dosage = egiszMedication.Dosage ?? existingMedication.Dosage;
                existingMedication.Frequency = egiszMedication.Frequency ?? existingMedication.Frequency;
                existingMedication.Route = egiszMedication.Route ?? existingMedication.Route;
                existingMedication.EndDate = egiszMedication.EndDate ?? existingMedication.EndDate;
                existingMedication.IsActive = egiszMedication.IsActive;
                existingMedication.Notes = egiszMedication.Notes ?? existingMedication.Notes;
                existingMedication.UpdatedAt = DateTime.UtcNow;
                updatedCount++;
            }
        }

        // Batch операция: добавляем все новые лекарства одним вызовом
        if (newMedications.Any())
        {
            context.Medications.AddRange(newMedications);
        }

        await context.SaveChangesAsync(cancellationToken);

        await LogAuditAsync(
            "egisz.medications.sync",
            $"Синхронизировано {medications.Count} лекарств для пациента {patientId} (добавлено: {addedCount}, обновлено: {updatedCount})",
            cancellationToken,
            entityType: "Patient",
            entityId: patientId.ToString());

        _logger.LogInformation(
            "Синхронизировано {Count} лекарств для пациента {PatientId} (добавлено: {Added}, обновлено: {Updated})",
            medications.Count,
            patientId,
            addedCount,
            updatedCount);
    }

    /// <summary>
    /// Логирование в UserActivityLog (если доступен)
    /// </summary>
    private async Task LogAuditAsync(
        string action,
        string description,
        CancellationToken cancellationToken,
        string? entityType = null,
        string? entityId = null)
    {
        if (_userActivityService != null)
        {
            try
            {
                // TODO: Получить реальный UserId из контекста (через IHttpContextAccessor)
                var userId = Guid.Empty; // Временное значение - будет получено из контекста
                await _userActivityService.LogActivityAsync(
                    userId,
                    action,
                    description,
                    entityType: entityType,
                    entityId: entityId != null ? Guid.Parse(entityId) : null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ошибка логирования в UserActivityLog для действия {Action}", action);
            }
        }
    }
}


