using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Commands;

/// <summary>
/// CQRS Command: Создать сотрудника
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class CreateStaffCommand : IRequest<object>
{
    public CreateStaffDto Dto { get; }

    public CreateStaffCommand(CreateStaffDto dto)
    {
        Dto = dto;
    }
}

/// <summary>
/// DTO для создания сотрудника
/// </summary>
public class CreateStaffDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public int Gender { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string Position { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public string? Qualifications { get; set; }
    public string? MedicalLicense { get; set; }
    public DateTime? LicenseExpiryDate { get; set; }
    public string? CertificatesJson { get; set; }
    public DateTime? HireDate { get; set; }
    public string? WorkScheduleJson { get; set; }
    public bool ExcludeFromSchedule { get; set; } = false;
}

/// <summary>
/// CQRS Command Handler: Обработчик команды создания сотрудника
/// </summary>
public class CreateStaffCommandHandler : IRequestHandler<CreateStaffCommand, object>
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CreateStaffCommandHandler> _logger;

    public CreateStaffCommandHandler(
        RehabCenterDbContext context,
        ILogger<CreateStaffCommandHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<object> Handle(CreateStaffCommand request, CancellationToken cancellationToken)
    {
        var staff = new Staff
        {
            FirstName = request.Dto.FirstName,
            LastName = request.Dto.LastName,
            MiddleName = request.Dto.MiddleName,
            DateOfBirth = request.Dto.DateOfBirth,
            Gender = (Core.Enums.Gender)request.Dto.Gender,
            Phone = request.Dto.Phone,
            Email = request.Dto.Email,
            Address = request.Dto.Address,
            Position = request.Dto.Position,
            Specialization = request.Dto.Specialization,
            Qualifications = request.Dto.Qualifications,
            MedicalLicense = request.Dto.MedicalLicense,
            LicenseExpiryDate = request.Dto.LicenseExpiryDate,
            CertificatesJson = request.Dto.CertificatesJson,
            HireDate = request.Dto.HireDate ?? DateTime.UtcNow,
            WorkScheduleJson = request.Dto.WorkScheduleJson,
            IsActive = true,
            ExcludeFromSchedule = request.Dto.ExcludeFromSchedule,
            CreatedAt = DateTime.UtcNow
        };

        _context.Staff.Add(staff);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Staff created: {StaffId} - {FullName}", staff.Id, $"{staff.LastName} {staff.FirstName}");

        return new
        {
            staff.Id,
            FullName = $"{staff.LastName} {staff.FirstName} {staff.MiddleName ?? ""}".Trim(),
            staff.Position,
            staff.Email,
            staff.Phone,
            staff.IsActive
        };
    }
}

