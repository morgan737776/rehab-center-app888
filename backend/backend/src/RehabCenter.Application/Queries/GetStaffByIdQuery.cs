using MediatR;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Queries;

/// <summary>
/// CQRS Query: Получить сотрудника по ID
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class GetStaffByIdQuery : IRequest<object?>
{
    public Guid StaffId { get; }

    public GetStaffByIdQuery(Guid staffId)
    {
        StaffId = staffId;
    }
}

/// <summary>
/// CQRS Query Handler: Обработчик запроса получения сотрудника
/// </summary>
public class GetStaffByIdQueryHandler : IRequestHandler<GetStaffByIdQuery, object?>
{
    private readonly RehabCenterDbContext _context;

    public GetStaffByIdQueryHandler(RehabCenterDbContext context)
    {
        _context = context;
    }

    public async Task<object?> Handle(GetStaffByIdQuery request, CancellationToken cancellationToken)
    {
        // Используем обычный запрос с AsSplitQuery() для оптимизации множественных Include
        var staffQuery = _context.Staff
            .Where(s => s.Id == request.StaffId && !s.IsDeleted)
            .Include(s => s.StaffRooms.Where(sr => !sr.IsDeleted && sr.UnassignedDate == null))
                .ThenInclude(sr => sr.Room)
            .Include(s => s.StaffEquipments.Where(se => !se.IsDeleted && se.UnassignedDate == null))
                .ThenInclude(se => se.Equipment)
            .Include(s => s.Appointments.Where(a => !a.IsDeleted))
            .Include(s => s.Absences.Where(a => !a.IsDeleted))
            .AsNoTracking()
            .AsSplitQuery(); // Разделяем запрос на несколько для оптимизации

        var staff = await staffQuery
            .Select(s => new
            {
                s.Id,
                FullName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                s.FirstName,
                s.LastName,
                s.MiddleName,
                s.DateOfBirth,
                s.Gender,
                s.Phone,
                s.Email,
                s.Address,
                s.Position,
                s.Specialization,
                s.Qualifications,
                s.MedicalLicense,
                s.LicenseExpiryDate,
                s.CertificatesJson,
                s.HireDate,
                s.TerminationDate,
                s.WorkScheduleJson,
                s.IsActive,
                s.ExcludeFromSchedule,
                UserEmail = s.User != null ? s.User.Email : null,
                UserId = s.UserId,
                UpcomingAbsences = s.Absences.Count(a => !a.IsDeleted && a.EndDate >= DateTime.UtcNow && !a.IsApproved),
                AppointmentsCount = s.Appointments.Count(a => !a.IsDeleted && a.ScheduledDateTime.Date == DateTime.UtcNow.Date),
                // Связи с кабинетами
                Rooms = s.StaffRooms
                    .Where(sr => !sr.IsDeleted && sr.UnassignedDate == null)
                    .Select(sr => new
                    {
                        sr.Id,
                        sr.RoomId,
                        RoomName = sr.Room.Name,
                        RoomNumber = sr.Room.Number,
                        sr.IsPrimary,
                        sr.AssignedDate
                    })
                    .ToList(),
                // Связи с оборудованием
                Equipment = s.StaffEquipments
                    .Where(se => !se.IsDeleted && se.UnassignedDate == null)
                    .Select(se => new
                    {
                        se.Id,
                        se.EquipmentId,
                        EquipmentName = se.Equipment.Name,
                        EquipmentModel = se.Equipment.Model,
                        se.IsResponsible,
                        se.AssignedDate
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return staff;
    }
}

