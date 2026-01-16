using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Queries;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Queries;

/// <summary>
/// Unit тесты для GetCourseByIdQueryHandler
/// </summary>
public class GetCourseByIdQueryHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;

    public GetCourseByIdQueryHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
    }

    [Fact]
    public async Task Handle_ValidId_ReturnsCourseObject()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetCourseByIdQueryHandler(context);

        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);

        var course = new RehabilitationCourse
        {
            PatientId = patient.Id,
            FormType = RehabFormType.Outpatient,
            Status = CourseStatus.Active,
            StartDate = DateTime.UtcNow,
            PlannedEndDate = DateTime.UtcNow.AddDays(30),
            Diagnosis = "Посттравматическая реабилитация",
            TreatmentPlan = "Комплексная реабилитация",
            Goals = "Восстановление двигательных функций",
        };
        context.RehabilitationCourses.Add(course);
        await context.SaveChangesAsync();

        var query = new GetCourseByIdQuery(course.Id);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        dynamic courseObj = result!;
        Assert.Equal(course.Id, (Guid)courseObj.Id);
        Assert.Equal(patient.Id, (Guid)courseObj.PatientId);
        Assert.Equal(course.FormType, courseObj.FormType);
        Assert.Equal(course.Diagnosis, courseObj.Diagnosis.ToString());
    }

    [Fact]
    public async Task Handle_InvalidId_ReturnsNull()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetCourseByIdQueryHandler(context);

        var query = new GetCourseByIdQuery(Guid.NewGuid());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }
}


