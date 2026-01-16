using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для управления листом ожидания
/// </summary>
public interface IWaitingListService
{
    Task<WaitingListEntry?> AddToWaitingListAsync(Guid callRecordId, CommitteeType committeeType, CommitteeFloor floor, Guid? patientId, DateTime? preferredDate);
    Task<List<WaitingListEntry>> GetWaitingListAsync(CommitteeType? committeeType, CommitteeFloor? floor, bool onlyActive = true);
    Task<bool> RemoveFromWaitingListAsync(Guid entryId);
    Task<bool> TryAssignFromWaitingListAsync(CommitteeType committeeType, CommitteeFloor floor, DateTime availableDateTime);
}

public class WaitingListService : IWaitingListService
{
    private readonly RehabCenterDbContext _context;

    public WaitingListService(RehabCenterDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Добавить в лист ожидания
    /// </summary>
    public async Task<WaitingListEntry?> AddToWaitingListAsync(
        Guid callRecordId, 
        CommitteeType committeeType, 
        CommitteeFloor floor, 
        Guid? patientId, 
        DateTime? preferredDate)
    {
        // Проверяем, не добавлен ли уже
        var exists = await _context.WaitingListEntries
            .AnyAsync(wle => wle.CallRecordId == callRecordId && 
                           wle.CommitteeType == committeeType &&
                           wle.Floor == floor &&
                           wle.IsActive &&
                           !wle.IsDeleted);

        if (exists)
            return null;

        var entry = new WaitingListEntry
        {
            CallRecordId = callRecordId,
            PatientId = patientId,
            CommitteeType = committeeType,
            Floor = floor,
            Priority = WaitingListPriority.Normal,
            AddedDate = DateTime.UtcNow,
            PreferredDate = preferredDate,
            IsActive = true
        };

        _context.WaitingListEntries.Add(entry);
        await _context.SaveChangesAsync();

        return entry;
    }

    /// <summary>
    /// Получить лист ожидания
    /// </summary>
    public async Task<List<WaitingListEntry>> GetWaitingListAsync(
        CommitteeType? committeeType, 
        CommitteeFloor? floor, 
        bool onlyActive = true)
    {
        var query = _context.WaitingListEntries
            .Where(wle => !wle.IsDeleted)
            .Include(wle => wle.CallRecord)
                .ThenInclude(cr => cr.Operator)
            .Include(wle => wle.Patient)
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(wle => wle.IsActive);
        }

        if (committeeType.HasValue)
        {
            query = query.Where(wle => wle.CommitteeType == committeeType.Value);
        }

        if (floor.HasValue)
        {
            query = query.Where(wle => wle.Floor == floor.Value);
        }

        return await query
            .OrderByDescending(wle => wle.Priority)
            .ThenBy(wle => wle.AddedDate)
            .ToListAsync();
    }

    /// <summary>
    /// Удалить из листа ожидания
    /// </summary>
    public async Task<bool> RemoveFromWaitingListAsync(Guid entryId)
    {
        var entry = await _context.WaitingListEntries
            .FirstOrDefaultAsync(wle => wle.Id == entryId && !wle.IsDeleted);

        if (entry == null)
            return false;

        entry.IsActive = false;
        entry.UpdatedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Попытка назначить запись из листа ожидания при освобождении слота
    /// </summary>
    public async Task<bool> TryAssignFromWaitingListAsync(
        CommitteeType committeeType, 
        CommitteeFloor floor, 
        DateTime availableDateTime)
    {
        // Находим первую активную запись в листе ожидания
        var waitingEntry = await _context.WaitingListEntries
            .Where(wle => wle.IsActive &&
                         !wle.IsDeleted &&
                         wle.CommitteeType == committeeType &&
                         wle.Floor == floor)
            .Include(wle => wle.CallRecord)
            .OrderByDescending(wle => wle.Priority)
            .ThenBy(wle => wle.AddedDate)
            .FirstOrDefaultAsync();

        if (waitingEntry == null)
            return false;

        // Проверяем доступность слота
        var isAvailable = !await _context.CommitteeAppointments
            .AnyAsync(ca => !ca.IsDeleted &&
                          ca.CommitteeType == committeeType &&
                          ca.Floor == floor &&
                          ca.Status != CommitteeAppointmentStatus.Cancelled &&
                          ca.ScheduledDateTime >= availableDateTime &&
                          ca.ScheduledDateTime < availableDateTime.AddHours(1));

        if (!isAvailable)
            return false;

        // Создаём запись на комиссию
        var appointment = new CommitteeAppointment
        {
            CallRecordId = waitingEntry.CallRecordId,
            PatientId = waitingEntry.PatientId,
            CommitteeType = committeeType,
            Floor = floor,
            ScheduledDateTime = availableDateTime,
            Status = CommitteeAppointmentStatus.Scheduled,
            WaitingListEntryId = waitingEntry.Id
        };

        // Используем транзакцию с IsolationLevel.Serializable для критичной операции (appointment + callRecord + waitingListEntry)
        // Serializable предотвращает фантомные чтения при высокой конкуренции
        using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            // Обновляем статус звонка
            var callRecord = await _context.CallRecords
                .FirstOrDefaultAsync(cr => cr.Id == waitingEntry.CallRecordId);
            
            if (callRecord != null)
            {
                if (committeeType == CommitteeType.Screening)
                {
                    callRecord.Status = CallRecordStatus.ScreeningAssigned;
                }
                else if (committeeType == CommitteeType.MedicalCommission)
                {
                    callRecord.Status = CallRecordStatus.MedicalCommissionAssigned;
                }
            }

            _context.CommitteeAppointments.Add(appointment);
            
            waitingEntry.IsActive = false;
            waitingEntry.AssignedDate = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return true;
    }
}
