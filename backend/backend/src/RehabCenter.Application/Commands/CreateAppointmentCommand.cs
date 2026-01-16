using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Schedule;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Commands;

/// <summary>
/// CQRS Command: Создать назначение
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class CreateAppointmentCommand : IRequest<object>
{
    public CreateAppointmentWithResourcesDto Dto { get; }

    public CreateAppointmentCommand(CreateAppointmentWithResourcesDto dto)
    {
        Dto = dto;
    }
}

/// <summary>
/// CQRS Command Handler: Обработчик команды создания назначения
/// </summary>
public class CreateAppointmentCommandHandler : IRequestHandler<CreateAppointmentCommand, object>
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CreateAppointmentCommandHandler> _logger;

    public CreateAppointmentCommandHandler(
        RehabCenterDbContext context,
        ILogger<CreateAppointmentCommandHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<object> Handle(CreateAppointmentCommand request, CancellationToken cancellationToken)
    {
        // Валидация существования сущностей
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == request.Dto.PatientId && !p.IsDeleted, cancellationToken);
        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {request.Dto.PatientId} not found");

        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == request.Dto.StaffId && !s.IsDeleted, cancellationToken);
        if (staff == null)
            throw new KeyNotFoundException($"Staff with ID {request.Dto.StaffId} not found");

        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Id == request.Dto.ServiceId && !s.IsDeleted, cancellationToken);
        if (service == null)
            throw new KeyNotFoundException($"Service with ID {request.Dto.ServiceId} not found");

        // Создаем назначение
        var appointment = new Appointment
        {
            PatientId = request.Dto.PatientId,
            CourseId = request.Dto.CourseId,
            ServiceId = request.Dto.ServiceId,
            StaffId = request.Dto.StaffId,
            ResourceId = request.Dto.PrimaryResourceId,
            FormType = request.Dto.FormType,
            ScheduledDateTime = request.Dto.ScheduledDateTime,
            DurationMinutes = request.Dto.DurationMinutes,
            Status = AppointmentStatus.Scheduled,
            Notes = request.Dto.Notes,
            LocationAddress = request.Dto.LocationAddress,
            LocationLatitude = request.Dto.LocationLatitude,
            LocationLongitude = request.Dto.LocationLongitude,
            MobileBrigadeId = request.Dto.MobileBrigadeId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync(cancellationToken);

        // Добавляем сотрудников
        // Если указаны StaffMembers, используем их, иначе создаем запись для основного сотрудника
        var staffMembersToAdd = new List<AppointmentStaff>();
        
        if (request.Dto.StaffMembers != null && request.Dto.StaffMembers.Any())
        {
            // Проверяем, что все сотрудники существуют
            var staffIds = request.Dto.StaffMembers.Select(s => s.StaffId).ToList();
            var existingStaff = await _context.Staff
                .Where(s => staffIds.Contains(s.Id) && !s.IsDeleted)
                .ToListAsync(cancellationToken);
            
            if (existingStaff.Count != staffIds.Count)
            {
                var missingIds = staffIds.Except(existingStaff.Select(s => s.Id)).ToList();
                throw new KeyNotFoundException($"One or more staff members not found: {string.Join(", ", missingIds)}");
            }
            
            staffMembersToAdd = request.Dto.StaffMembers.Select(s => new AppointmentStaff
            {
                AppointmentId = appointment.Id,
                StaffId = s.StaffId,
                Role = s.Role,
                IsPrimary = s.IsPrimary,
                Notes = s.Notes,
                CreatedAt = DateTime.UtcNow
            }).ToList();
        }
        else
        {
            // Для обратной совместимости создаем запись для основного сотрудника
            staffMembersToAdd.Add(new AppointmentStaff
            {
                AppointmentId = appointment.Id,
                StaffId = request.Dto.StaffId,
                Role = "Primary",
                IsPrimary = true,
                CreatedAt = DateTime.UtcNow
            });
        }

        _context.AppointmentStaff.AddRange(staffMembersToAdd);

        // Добавляем ресурсы, если указаны
        if (request.Dto.Resources != null && request.Dto.Resources.Any())
        {
            var appointmentResources = request.Dto.Resources.Select(r => new AppointmentResource
            {
                AppointmentId = appointment.Id,
                ResourceId = r.ResourceId,
                Role = r.Role,
                StartTime = r.StartTime ?? appointment.ScheduledDateTime,
                EndTime = r.EndTime ?? appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes),
                Notes = r.Notes,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            _context.AppointmentResources.AddRange(appointmentResources);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Appointment created: {AppointmentId} with {StaffCount} staff members", 
            appointment.Id, staffMembersToAdd.Count);

        return new
        {
            appointment.Id,
            appointment.PatientId,
            appointment.StaffId,
            appointment.ServiceId,
            appointment.ScheduledDateTime,
            appointment.Status
        };
    }
}

