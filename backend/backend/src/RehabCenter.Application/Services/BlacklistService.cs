using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с чёрным списком
/// </summary>
public interface IBlacklistService
{
    Task<bool> IsBlacklistedAsync(string firstName, string lastName, string? middleName, string? phone = null);
    Task<bool> AddToBlacklistAsync(Guid callRecordId, Guid staffId, string reason, string? notes = null);
    Task<bool> AddToBlacklistAsync(string firstName, string lastName, string? middleName, Guid staffId, string reason, string? phone = null, string? snils = null, string? notes = null);
    Task<bool> RemoveFromBlacklistAsync(Guid blacklistId);
    Task<List<Blacklist>> GetAllActiveAsync();
    Task<Blacklist?> GetByIdAsync(Guid id);
}

public class BlacklistService : IBlacklistService
{
    private readonly RehabCenterDbContext _context;

    public BlacklistService(RehabCenterDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Проверка, находится ли лицо в чёрном списке
    /// </summary>
    public async Task<bool> IsBlacklistedAsync(string firstName, string lastName, string? middleName, string? phone = null)
    {
        // Используем ToLower() для регистронезависимого сравнения, так как EF Core не поддерживает StringComparison в LINQ
        var firstNameLower = firstName?.ToLower() ?? string.Empty;
        var lastNameLower = lastName?.ToLower() ?? string.Empty;
        var middleNameLower = middleName?.ToLower() ?? string.Empty;
        var phoneLower = phone?.ToLower() ?? string.Empty;

        var query = _context.Blacklists
            .Where(b => b.IsActive && !b.IsDeleted)
            .Where(b => b.FirstName.ToLower() == firstNameLower &&
                       b.LastName.ToLower() == lastNameLower);

        if (!string.IsNullOrEmpty(middleName))
        {
            query = query.Where(b => b.MiddleName != null && 
                                    b.MiddleName.ToLower() == middleNameLower);
        }
        else
        {
            query = query.Where(b => b.MiddleName == null || string.IsNullOrEmpty(b.MiddleName));
        }

        if (!string.IsNullOrEmpty(phone))
        {
            query = query.Where(b => b.Phone != null && b.Phone.ToLower() == phoneLower);
        }

        return await query.AnyAsync();
    }

    /// <summary>
    /// Добавление в чёрный список из звонка
    /// </summary>
    public async Task<bool> AddToBlacklistAsync(Guid callRecordId, Guid staffId, string reason, string? notes = null)
    {
        var callRecord = await _context.CallRecords
            .Include(cr => cr.Operator)
            .FirstOrDefaultAsync(cr => cr.Id == callRecordId && !cr.IsDeleted);

        if (callRecord == null)
            return false;

        // Проверяем, не добавлен ли уже
        var exists = await IsBlacklistedAsync(callRecord.FirstName, callRecord.LastName, callRecord.MiddleName, callRecord.Phone);
        if (exists)
            return false;

        var blacklist = new Blacklist
        {
            FirstName = callRecord.FirstName,
            LastName = callRecord.LastName,
            MiddleName = callRecord.MiddleName,
            Phone = callRecord.Phone,
            Reason = reason,
            Notes = notes,
            AddedByStaffId = staffId,
            CallRecordId = callRecordId,
            AddedDate = DateTime.UtcNow,
            IsActive = true
        };

        _context.Blacklists.Add(blacklist);

        // Обновляем статус звонка
        callRecord.Status = Core.Enums.CallRecordStatus.Blacklisted;

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Добавление в чёрный список вручную
    /// </summary>
    public async Task<bool> AddToBlacklistAsync(string firstName, string lastName, string? middleName, Guid staffId, string reason, string? phone = null, string? snils = null, string? notes = null)
    {
        try
        {
            var exists = await IsBlacklistedAsync(firstName, lastName, middleName, phone);
            if (exists)
                return false;

            // Проверка существования Staff
            var staffExists = await _context.Staff.AnyAsync(s => s.Id == staffId && !s.IsDeleted);
            if (!staffExists)
            {
                throw new Exception($"Staff с ID {staffId} не найден");
            }

            var blacklist = new Blacklist
            {
                FirstName = firstName,
                LastName = lastName,
                MiddleName = middleName,
                Phone = phone,
                SNILS = snils,
                Reason = reason,
                Notes = notes,
                AddedByStaffId = staffId,
                AddedDate = DateTime.UtcNow,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Blacklists.Add(blacklist);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            throw new Exception($"Ошибка при добавлении в чёрный список: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Удаление из чёрного списка (деактивация)
    /// </summary>
    public async Task<bool> RemoveFromBlacklistAsync(Guid blacklistId)
    {
        var blacklist = await _context.Blacklists
            .FirstOrDefaultAsync(b => b.Id == blacklistId && !b.IsDeleted);

        if (blacklist == null)
            return false;

        blacklist.IsActive = false;
        blacklist.UpdatedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Получить все активные записи чёрного списка
    /// </summary>
    public async Task<List<Blacklist>> GetAllActiveAsync()
    {
        return await _context.Blacklists
            .Where(b => b.IsActive && !b.IsDeleted)
            .Include(b => b.AddedByStaff)
            .OrderByDescending(b => b.AddedDate)
            .ToListAsync();
    }

    /// <summary>
    /// Получить запись по ID
    /// </summary>
    public async Task<Blacklist?> GetByIdAsync(Guid id)
    {
        return await _context.Blacklists
            .Include(b => b.AddedByStaff)
            .Include(b => b.CallRecord)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);
    }
}

