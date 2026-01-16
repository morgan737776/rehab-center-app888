using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Commands;

/// <summary>
/// CQRS Command: Создать курс реабилитации
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class CreateCourseCommand : IRequest<object>
{
    public CreateCourseDto Dto { get; }

    public CreateCourseCommand(CreateCourseDto dto)
    {
        Dto = dto;
    }
}

/// <summary>
/// DTO для создания курса реабилитации
/// </summary>
public class CreateCourseDto
{
    public Guid PatientId { get; set; }
    public Guid? RehabProgramId { get; set; }
    public RehabFormType FormType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? Goals { get; set; }
    public Guid? AssignedMobileBrigadeId { get; set; }
}

/// <summary>
/// CQRS Command Handler: Обработчик команды создания курса реабилитации
/// </summary>
public class CreateCourseCommandHandler : IRequestHandler<CreateCourseCommand, object>
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CreateCourseCommandHandler> _logger;

    public CreateCourseCommandHandler(
        RehabCenterDbContext context,
        ILogger<CreateCourseCommandHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<object> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
    {
        // Валидация существования пациента
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == request.Dto.PatientId && !p.IsDeleted, cancellationToken);
        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {request.Dto.PatientId} not found");

        // Валидация программы реабилитации (если указана)
        if (request.Dto.RehabProgramId.HasValue)
        {
            var program = await _context.RehabPrograms
                .FirstOrDefaultAsync(p => p.Id == request.Dto.RehabProgramId.Value && !p.IsDeleted, cancellationToken);
            if (program == null)
                throw new KeyNotFoundException($"RehabProgram with ID {request.Dto.RehabProgramId.Value} not found");
        }

        // Валидация бригады (если указана для мобильной формы)
        if (request.Dto.FormType == RehabFormType.Mobile && request.Dto.AssignedMobileBrigadeId.HasValue)
        {
            var brigade = await _context.MobileBrigades
                .FirstOrDefaultAsync(b => b.Id == request.Dto.AssignedMobileBrigadeId.Value && !b.IsDeleted, cancellationToken);
            if (brigade == null)
                throw new KeyNotFoundException($"MobileBrigade with ID {request.Dto.AssignedMobileBrigadeId.Value} not found");
        }

        // Создаем курс
        var course = new RehabilitationCourse
        {
            PatientId = request.Dto.PatientId,
            RehabProgramId = request.Dto.RehabProgramId,
            FormType = request.Dto.FormType,
            Status = CourseStatus.Active,
            StartDate = request.Dto.StartDate,
            PlannedEndDate = request.Dto.PlannedEndDate,
            Diagnosis = request.Dto.Diagnosis,
            TreatmentPlan = request.Dto.TreatmentPlan,
            Goals = request.Dto.Goals,
            AssignedMobileBrigadeId = request.Dto.AssignedMobileBrigadeId,
            CreatedAt = DateTime.UtcNow
        };

        _context.RehabilitationCourses.Add(course);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Rehabilitation course created: {CourseId} for patient {PatientId}", 
            course.Id, request.Dto.PatientId);

        return new
        {
            course.Id,
            course.PatientId,
            course.FormType,
            course.Status,
            course.StartDate,
            course.PlannedEndDate,
            ProgramName = course.RehabProgram != null ? course.RehabProgram.Name : null
        };
    }
}

