using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Queries;

/// <summary>
/// Compiled Queries для оптимизации частых запросов
/// Эти запросы компилируются один раз и переиспользуются, что повышает производительность
/// </summary>
public static class CompiledQueries
{
    /// <summary>
    /// Получить пациента по ID (compiled query для оптимизации)
    /// </summary>
    public static readonly Func<RehabCenterDbContext, Guid, Task<Patient?>> GetPatientById = 
        EF.CompileAsyncQuery(
            (RehabCenterDbContext db, Guid id) => 
                db.Patients
                    .Where(p => p.Id == id && !p.IsDeleted)
                    .FirstOrDefault());

    /// <summary>
    /// Получить пациента с диагнозами и курсами (compiled query)
    /// </summary>
    public static readonly Func<RehabCenterDbContext, Guid, Task<Patient?>> GetPatientWithDetails = 
        EF.CompileAsyncQuery(
            (RehabCenterDbContext db, Guid id) => 
                db.Patients
                    .Include(p => p.Diagnoses.Where(d => !d.IsDeleted))
                    .Include(p => p.RehabilitationCourses.Where(c => !c.IsDeleted))
                    .Where(p => p.Id == id && !p.IsDeleted)
                    .FirstOrDefault());

    /// <summary>
    /// Проверить существование пациента (compiled query)
    /// </summary>
    public static readonly Func<RehabCenterDbContext, Guid, Task<bool>> PatientExists = 
        EF.CompileAsyncQuery(
            (RehabCenterDbContext db, Guid id) => 
                db.Patients.Any(p => p.Id == id && !p.IsDeleted));

    // GetActivePatients: Compiled Query не поддерживается для IAsyncEnumerable из IOrderedQueryable
    // Используйте обычный запрос с AsNoTracking() для оптимизации

    /// <summary>
    /// Получить сотрудника по ID (compiled query)
    /// </summary>
    public static readonly Func<RehabCenterDbContext, Guid, Task<Staff?>> GetStaffById = 
        EF.CompileAsyncQuery(
            (RehabCenterDbContext db, Guid id) => 
                db.Staff
                    .Where(s => s.Id == id && !s.IsDeleted && s.IsActive)
                    .FirstOrDefault());

    /// <summary>
    /// Получить назначение по ID (compiled query)
    /// </summary>
    public static readonly Func<RehabCenterDbContext, Guid, Task<Appointment?>> GetAppointmentById = 
        EF.CompileAsyncQuery(
            (RehabCenterDbContext db, Guid id) => 
                db.Appointments
                    .Where(a => a.Id == id && !a.IsDeleted)
                    .FirstOrDefault());

    // ПРИМЕЧАНИЕ: Compiled queries с Include и фильтрацией не поддерживаются EF Core
    // Используйте обычные запросы с AsNoTracking() и AsSplitQuery() для оптимизации
    // Эти методы можно использовать как extension methods в сервисах
}

