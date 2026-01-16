using MediatR;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Queries;

/// <summary>
/// CQRS Query: Получить назначение по ID
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class GetAppointmentByIdQuery : IRequest<object?>
{
    public Guid AppointmentId { get; }

    public GetAppointmentByIdQuery(Guid appointmentId)
    {
        AppointmentId = appointmentId;
    }
}

/// <summary>
/// CQRS Query Handler: Обработчик запроса получения назначения
/// </summary>
public class GetAppointmentByIdQueryHandler : IRequestHandler<GetAppointmentByIdQuery, object?>
{
    private readonly RehabCenterDbContext _context;

    public GetAppointmentByIdQueryHandler(RehabCenterDbContext context)
    {
        _context = context;
    }

    public async Task<object?> Handle(GetAppointmentByIdQuery request, CancellationToken cancellationToken)
    {
        // Используем обычный запрос с AsSplitQuery() для оптимизации множественных Include
        var appointmentQuery = _context.Appointments
            .Where(a => a.Id == request.AppointmentId && !a.IsDeleted)
            .Include(a => a.Patient)
            .Include(a => a.Staff)
            .Include(a => a.Service)
            .Include(a => a.Room)
            .Include(a => a.AppointmentResources.Where(ar => !ar.IsDeleted))
                .ThenInclude(ar => ar.Resource)
            .Include(a => a.AppointmentStaff.Where(as_ => !as_.IsDeleted))
                .ThenInclude(as_ => as_.Staff)
            .AsNoTracking()
            .AsSplitQuery(); // Разделяем запрос на несколько для оптимизации

        var appointment = await appointmentQuery
            .Select(a => new
            {
                a.Id,
                a.PatientId,
                PatientName = $"{a.Patient.LastName} {a.Patient.FirstName}",
                a.StaffId,
                StaffName = $"{a.Staff.LastName} {a.Staff.FirstName}",
                StaffMembers = a.AppointmentStaff.Select(as_ => new
                {
                    as_.StaffId,
                    StaffName = $"{as_.Staff.LastName} {as_.Staff.FirstName}",
                    as_.Role,
                    as_.IsPrimary,
                    as_.Notes
                }).ToList(),
                a.ServiceId,
                ServiceName = a.Service.Name,
                a.ResourceId,
                ResourceName = a.Room != null ? a.Room.Name : null,
                a.ScheduledDateTime,
                a.DurationMinutes,
                EndTime = a.ScheduledDateTime.AddMinutes(a.DurationMinutes),
                a.ActualStartTime,
                a.ActualEndTime,
                Status = a.Status.ToString(),
                a.FormType,
                a.Notes,
                a.CancellationReason,
                Resources = a.AppointmentResources.Select(ar => new
                {
                    ar.ResourceId,
                    ResourceName = ar.Resource.Name,
                    ar.Role
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return appointment;
    }
}

