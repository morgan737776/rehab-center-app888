using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с записями звонков
/// </summary>
public interface ICallRecordService
{
    Task<string> GenerateCallNumberAsync();
    Task<CallRecord?> CreateCallRecordAsync(CallRecord callRecord);
    Task<CallRecord?> GetByIdAsync(Guid id);
    Task<List<CallRecord>> GetCallRecordsAsync(int page, int pageSize, string? search, CallRecordStatus? status, Guid? operatorId, DateTime? startDate, DateTime? endDate);
    Task<CallRecord?> UpdateCallRecordAsync(Guid id, CallRecord updated);
    Task<bool> DeleteCallRecordAsync(Guid id);
    Task<int> GetTotalCountAsync(string? search, CallRecordStatus? status, Guid? operatorId, DateTime? startDate, DateTime? endDate);
    Task<List<CallRecord>> GetCallRecordsByPatientIdAsync(Guid patientId);
}

public class CallRecordService : ICallRecordService
{
    private readonly RehabCenterDbContext _context;
    private readonly IBlacklistService _blacklistService;

    public CallRecordService(RehabCenterDbContext context, IBlacklistService blacklistService)
    {
        _context = context;
        _blacklistService = blacklistService;
    }

    /// <summary>
    /// Нормализация телефона (убирает все форматирование)
    /// </summary>
    private static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrEmpty(phone)) return string.Empty;
        return phone.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Replace("+", "");
    }

    /// <summary>
    /// Генерация уникального номера звонка: CALL-YYYYMMDD-XXXX
    /// </summary>
    public async Task<string> GenerateCallNumberAsync()
    {
        var today = DateTime.UtcNow.Date;
        var prefix = $"CALL-{today:yyyyMMdd}-";
        
        var lastCall = await _context.CallRecords
            .Where(cr => cr.CallNumber.StartsWith(prefix))
            .OrderByDescending(cr => cr.CallNumber)
            .FirstOrDefaultAsync();

        int sequence = 1;
        if (lastCall != null && lastCall.CallNumber.Length > prefix.Length)
        {
            var lastSequence = lastCall.CallNumber.Substring(prefix.Length);
            if (int.TryParse(lastSequence, out int lastNum))
            {
                sequence = lastNum + 1;
            }
        }

        return $"{prefix}{sequence:D4}";
    }

    /// <summary>
    /// Создание новой записи звонка с проверкой чёрного списка
    /// </summary>
    public async Task<CallRecord?> CreateCallRecordAsync(CallRecord callRecord)
    {
        try
        {
            // Проверка чёрного списка
            var isBlacklisted = await _blacklistService.IsBlacklistedAsync(
                callRecord.FirstName, 
                callRecord.LastName, 
                callRecord.MiddleName, 
                callRecord.Phone);

            if (isBlacklisted)
            {
                callRecord.Status = CallRecordStatus.Blacklisted;
                // Логируем попытку регистрации заблокированного лица
                // TODO: Добавить в AuditLog
            }

            // Генерация номера звонка (всегда, чтобы гарантировать наличие значения)
            callRecord.CallNumber = await GenerateCallNumberAsync();

            // Проверка уникальности номера (повторная генерация при необходимости)
            var maxAttempts = 10;
            var attempt = 0;
            while (await _context.CallRecords.AnyAsync(cr => cr.CallNumber == callRecord.CallNumber) && attempt < maxAttempts)
            {
                callRecord.CallNumber = await GenerateCallNumberAsync();
                attempt++;
            }

            if (attempt >= maxAttempts)
            {
                throw new Exception("Не удалось сгенерировать уникальный номер звонка после нескольких попыток");
            }

            // CallDateTime уже установлен в контроллере из DTO, не перезаписываем
            // callRecord.CallDateTime = DateTime.UtcNow;
            if (callRecord.CallDateTime == default(DateTime))
            {
                callRecord.CallDateTime = DateTime.UtcNow;
            }
            callRecord.CreatedAt = DateTime.UtcNow;
            callRecord.UpdatedAt = DateTime.UtcNow;
            callRecord.IsDeleted = false;

            _context.CallRecords.Add(callRecord);
            await _context.SaveChangesAsync();

            return callRecord;
        }
        catch (Exception ex)
        {
            // Логируем ошибку для отладки
            throw new Exception($"Ошибка при создании записи звонка: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Получить запись по ID
    /// </summary>
    public async Task<CallRecord?> GetByIdAsync(Guid id)
    {
        return await _context.CallRecords
            .AsNoTracking() // Оптимизация: read-only запрос
            .Include(cr => cr.Operator)
            .Include(cr => cr.Patient)
            .Include(cr => cr.CommitteeAppointments)
                .ThenInclude(ca => ca.CommitteeMembers)
            .FirstOrDefaultAsync(cr => cr.Id == id && !cr.IsDeleted);
    }

    /// <summary>
    /// Получить список записей с фильтрацией и пагинацией
    /// </summary>
    public async Task<List<CallRecord>> GetCallRecordsAsync(
        int page, 
        int pageSize, 
        string? search, 
        CallRecordStatus? status, 
        Guid? operatorId, 
        DateTime? startDate, 
        DateTime? endDate)
    {
        var query = _context.CallRecords
            .AsNoTracking() // Оптимизация: read-only запрос
            .Where(cr => !cr.IsDeleted)
            .Include(cr => cr.Operator)
            .Include(cr => cr.Patient)
            .AsQueryable();

        // Поиск по ФИО или номеру звонка
        if (!string.IsNullOrEmpty(search))
        {
            // Нормализуем поисковый запрос на стороне приложения (убираем пробелы, скобки, дефисы, плюсы)
            var normalizedSearch = search.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Replace("+", "");
            
            // Проверяем, похож ли поисковый запрос на телефон (содержит цифры и имеет длину >= 7)
            var looksLikePhone = normalizedSearch.Length >= 7 && normalizedSearch.All(char.IsDigit);
            
            if (looksLikePhone && normalizedSearch != search)
            {
                // Если это похоже на телефон, используем нормализованный поиск
                // Загружаем все записи с телефонами для нормализованного поиска
                var allRecordsWithPhones = await _context.CallRecords
                    .AsNoTracking()
                    .Where(cr => !cr.IsDeleted && cr.Phone != null)
                    .Select(cr => new { cr.Id, cr.Phone })
                    .ToListAsync();
                
                // Фильтруем в памяти по нормализованным телефонам
                var normalizedPhoneIds = allRecordsWithPhones
                    .Where(cr => {
                        var normalizedPhone = NormalizePhone(cr.Phone);
                        // Проверяем, содержит ли нормализованный телефон поисковый запрос или наоборот
                        return normalizedPhone.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                               normalizedSearch.Contains(normalizedPhone, StringComparison.OrdinalIgnoreCase) ||
                               normalizedPhone.EndsWith(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                               normalizedSearch.EndsWith(normalizedPhone, StringComparison.OrdinalIgnoreCase);
                    })
                    .Select(cr => cr.Id)
                    .ToList();
                
                if (normalizedPhoneIds.Any())
                {
                    // Используем только нормализованный поиск по телефонам
                    query = _context.CallRecords
                        .AsNoTracking()
                        .Where(cr => !cr.IsDeleted && normalizedPhoneIds.Contains(cr.Id))
                        .Include(cr => cr.Operator)
                        .Include(cr => cr.Patient);
                }
                else
                {
                    // Если нормализованный поиск не дал результатов, пробуем прямой поиск
                    // Используем ToLower() для регистронезависимого поиска в PostgreSQL
                    var searchLower = search.ToLower().Trim();
                    query = query.Where(cr => 
                        cr.FirstName.ToLower().Contains(searchLower) ||
                        cr.LastName.ToLower().Contains(searchLower) ||
                        (cr.MiddleName != null && cr.MiddleName.ToLower().Contains(searchLower)) ||
                        cr.CallNumber.ToLower().Contains(searchLower) ||
                        (cr.Phone != null && cr.Phone.ToLower().Contains(searchLower))
                    );
                }
            }
            else
            {
                // Обычный поиск по всем полям (работает в SQL)
                // Используем ToLower() для регистронезависимого поиска в PostgreSQL
                var searchLower = search.ToLower().Trim();
                query = query.Where(cr => 
                    cr.FirstName.ToLower().Contains(searchLower) ||
                    cr.LastName.ToLower().Contains(searchLower) ||
                    (cr.MiddleName != null && cr.MiddleName.ToLower().Contains(searchLower)) ||
                    cr.CallNumber.ToLower().Contains(searchLower) ||
                    (cr.Phone != null && cr.Phone.ToLower().Contains(searchLower))
                );
            }
        }

        // Фильтр по статусу
        if (status.HasValue)
        {
            query = query.Where(cr => cr.Status == status.Value);
        }

        // Фильтр по оператору
        if (operatorId.HasValue)
        {
            query = query.Where(cr => cr.OperatorId == operatorId.Value);
        }

        // Фильтр по дате
        if (startDate.HasValue)
        {
            query = query.Where(cr => cr.CallDateTime >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(cr => cr.CallDateTime <= endDate.Value);
        }

        return await query
            .OrderByDescending(cr => cr.CallDateTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    /// <summary>
    /// Обновление записи звонка
    /// </summary>
    public async Task<CallRecord?> UpdateCallRecordAsync(Guid id, CallRecord updated)
    {
        var existing = await _context.CallRecords
            .FirstOrDefaultAsync(cr => cr.Id == id && !cr.IsDeleted);

        if (existing == null)
            return null;

        // Обновляем поля
        existing.FirstName = updated.FirstName;
        existing.LastName = updated.LastName;
        existing.MiddleName = updated.MiddleName;
        existing.DateOfBirth = updated.DateOfBirth;
        existing.Gender = updated.Gender;
        existing.Phone = updated.Phone;
        existing.Email = updated.Email;
        existing.Address = updated.Address;
        existing.AddressLatitude = updated.AddressLatitude;
        existing.AddressLongitude = updated.AddressLongitude;
        existing.DisabilityInfo = updated.DisabilityInfo;
        existing.DiseaseInfo = updated.DiseaseInfo;
        existing.ICD10Code = updated.ICD10Code;
        existing.Status = updated.Status;
        existing.Notes = updated.Notes;
        existing.PatientId = updated.PatientId;
        existing.AudioFilePath = updated.AudioFilePath;
        existing.Transcription = updated.Transcription;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return existing;
    }

    /// <summary>
    /// Удаление записи (мягкое удаление)
    /// </summary>
    public async Task<bool> DeleteCallRecordAsync(Guid id)
    {
        var callRecord = await _context.CallRecords
            .FirstOrDefaultAsync(cr => cr.Id == id && !cr.IsDeleted);

        if (callRecord == null)
            return false;

        callRecord.IsDeleted = true;
        callRecord.DeletedAt = DateTime.UtcNow;
        callRecord.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Получить общее количество записей (для пагинации)
    /// </summary>
    public async Task<int> GetTotalCountAsync(
        string? search, 
        CallRecordStatus? status, 
        Guid? operatorId, 
        DateTime? startDate, 
        DateTime? endDate)
    {
        var query = _context.CallRecords
            .Where(cr => !cr.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            // Нормализуем поисковый запрос (убираем пробелы, скобки, дефисы, плюсы для поиска по телефону)
            var normalizedSearch = search.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("-", "").Replace("+", "");
            
            // Проверяем, похож ли поисковый запрос на телефон (содержит цифры и имеет длину >= 7)
            var looksLikePhone = normalizedSearch.Length >= 7 && normalizedSearch.All(char.IsDigit);
            
            if (looksLikePhone && normalizedSearch != search)
            {
                // Если это похоже на телефон, используем нормализованный поиск
                var allRecordsWithPhones = await _context.CallRecords
                    .AsNoTracking()
                    .Where(cr => !cr.IsDeleted && cr.Phone != null)
                    .Select(cr => new { cr.Id, cr.Phone })
                    .ToListAsync();
                
                // Фильтруем в памяти по нормализованным телефонам
                var normalizedPhoneIds = allRecordsWithPhones
                    .Where(cr => {
                        var normalizedPhone = NormalizePhone(cr.Phone);
                        return normalizedPhone.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                               normalizedSearch.Contains(normalizedPhone, StringComparison.OrdinalIgnoreCase) ||
                               normalizedPhone.EndsWith(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                               normalizedSearch.EndsWith(normalizedPhone, StringComparison.OrdinalIgnoreCase);
                    })
                    .Select(cr => cr.Id)
                    .ToList();
                
                if (normalizedPhoneIds.Any())
                {
                    query = query.Where(cr => normalizedPhoneIds.Contains(cr.Id));
                }
                else
                {
                    // Если нормализованный поиск не дал результатов, пробуем прямой поиск
                    // Используем ToLower() для регистронезависимого поиска в PostgreSQL
                    var searchLower = search.ToLower().Trim();
                    query = query.Where(cr => 
                        cr.FirstName.ToLower().Contains(searchLower) ||
                        cr.LastName.ToLower().Contains(searchLower) ||
                        (cr.MiddleName != null && cr.MiddleName.ToLower().Contains(searchLower)) ||
                        cr.CallNumber.ToLower().Contains(searchLower) ||
                        (cr.Phone != null && cr.Phone.ToLower().Contains(searchLower))
                    );
                }
            }
            else
            {
                // Обычный поиск по всем полям (работает в SQL)
                // Используем ToLower() для регистронезависимого поиска в PostgreSQL
                var searchLower = search.ToLower().Trim();
                query = query.Where(cr => 
                    cr.FirstName.ToLower().Contains(searchLower) ||
                    cr.LastName.ToLower().Contains(searchLower) ||
                    (cr.MiddleName != null && cr.MiddleName.ToLower().Contains(searchLower)) ||
                    cr.CallNumber.ToLower().Contains(searchLower) ||
                    (cr.Phone != null && cr.Phone.ToLower().Contains(searchLower))
                );
            }
        }

        if (status.HasValue)
        {
            query = query.Where(cr => cr.Status == status.Value);
        }

        if (operatorId.HasValue)
        {
            query = query.Where(cr => cr.OperatorId == operatorId.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(cr => cr.CallDateTime >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(cr => cr.CallDateTime <= endDate.Value);
        }

        return await query.CountAsync();
    }

    /// <summary>
    /// Получить все звонки пациента (история звонков)
    /// Включает звонки, связанные с пациентом по PatientId
    /// </summary>
    public async Task<List<CallRecord>> GetCallRecordsByPatientIdAsync(Guid patientId)
    {
        return await _context.CallRecords
            .AsNoTracking()
            .Where(cr => !cr.IsDeleted && cr.PatientId == patientId)
            .Include(cr => cr.Operator)
            .Include(cr => cr.Patient)
            .Include(cr => cr.CommitteeAppointments)
                .ThenInclude(ca => ca.CommitteeMembers)
            .AsSplitQuery() // ✅ ЭТАП 2: Оптимизация N+1 - глубокие ThenInclude
            .OrderByDescending(cr => cr.CallDateTime)
            .ToListAsync();
    }
}
