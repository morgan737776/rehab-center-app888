using MediatR;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Queries;

/// <summary>
/// CQRS Query: Получить курс реабилитации по ID
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class GetCourseByIdQuery : IRequest<object?>
{
    public Guid CourseId { get; }

    public GetCourseByIdQuery(Guid courseId)
    {
        CourseId = courseId;
    }
}

/// <summary>
/// CQRS Query Handler: Обработчик запроса получения курса реабилитации
/// </summary>
public class GetCourseByIdQueryHandler : IRequestHandler<GetCourseByIdQuery, object?>
{
    private readonly RehabCenterDbContext _context;

    public GetCourseByIdQueryHandler(RehabCenterDbContext context)
    {
        _context = context;
    }

    public async Task<object?> Handle(GetCourseByIdQuery request, CancellationToken cancellationToken)
    {
        var course = await _context.RehabilitationCourses
            .AsNoTracking()
            .Where(c => c.Id == request.CourseId && !c.IsDeleted)
            .Select(c => new
            {
                c.Id,
                c.PatientId,
                PatientName = $"{c.Patient.FirstName} {c.Patient.LastName}",
                c.FormType,
                c.Status,
                c.StartDate,
                c.PlannedEndDate,
                c.EndDate,
                c.Diagnosis,
                c.TreatmentPlan,
                c.Goals,
                c.OutcomeNotes,
                c.Recommendations,
                ProgramName = c.RehabProgram != null ? c.RehabProgram.Name : null,
                ProgressMetricsCount = c.ProgressMetrics.Count(m => !m.IsDeleted)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return course;
    }
}

