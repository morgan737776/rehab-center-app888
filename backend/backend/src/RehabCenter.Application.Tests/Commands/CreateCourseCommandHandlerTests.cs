using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RehabCenter.Application.Commands;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Commands;

/// <summary>
/// Unit тесты для CreateCourseCommandHandler
/// </summary>
public class CreateCourseCommandHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;
    private readonly Mock<ILogger<CreateCourseCommandHandler>> _loggerMock;

    public CreateCourseCommandHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
        
        _loggerMock = new Mock<ILogger<CreateCourseCommandHandler>>();
    }

    [Fact]
    public async Task Handle_ValidDto_CreatesCourse()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateCourseCommandHandler(context, _loggerMock.Object);

        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var dto = new CreateCourseDto
        {
            PatientId = patient.Id,
            FormType = RehabFormType.Outpatient,
            StartDate = DateTime.UtcNow,
            PlannedEndDate = DateTime.UtcNow.AddDays(30),
            Diagnosis = "Посттравматическая реабилитация",
            TreatmentPlan = "Комплексная реабилитация",
            Goals = "Восстановление двигательных функций",
        };

        var command = new CreateCourseCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var course = await context.RehabilitationCourses
            .FirstOrDefaultAsync(c => c.PatientId == patient.Id);
        
        course.Should().NotBeNull();
        course!.Status.Should().Be(CourseStatus.Active);
        course.FormType.Should().Be(dto.FormType);
        course.Diagnosis.Should().Be(dto.Diagnosis);
    }

    [Fact]
    public async Task Handle_PatientNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateCourseCommandHandler(context, _loggerMock.Object);

        var dto = new CreateCourseDto
        {
            PatientId = Guid.NewGuid(),
            FormType = RehabFormType.Outpatient,
            StartDate = DateTime.UtcNow,
        };

        var command = new CreateCourseCommand(dto);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithRehabProgram_CreatesCourseWithProgram()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateCourseCommandHandler(context, _loggerMock.Object);

        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);

        var program = new RehabProgram
        {
            Name = "Стандартная программа реабилитации",
            Description = "Комплексная реабилитация",
        };
        context.RehabPrograms.Add(program);

        await context.SaveChangesAsync();

        var dto = new CreateCourseDto
        {
            PatientId = patient.Id,
            RehabProgramId = program.Id,
            FormType = RehabFormType.Outpatient,
            StartDate = DateTime.UtcNow,
        };

        var command = new CreateCourseCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var course = await context.RehabilitationCourses
            .Include(c => c.RehabProgram)
            .FirstOrDefaultAsync(c => c.PatientId == patient.Id);
        
        course.Should().NotBeNull();
        course!.RehabProgramId.Should().Be(program.Id);
        course.RehabProgram.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_MobileFormWithBrigade_CreatesCourseWithBrigade()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateCourseCommandHandler(context, _loggerMock.Object);

        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);

        var brigade = new MobileBrigade
        {
            Name = "Бригада №1",
            IsActive = true,
        };
        context.MobileBrigades.Add(brigade);

        await context.SaveChangesAsync();

        var dto = new CreateCourseDto
        {
            PatientId = patient.Id,
            FormType = RehabFormType.Mobile,
            StartDate = DateTime.UtcNow,
            AssignedMobileBrigadeId = brigade.Id,
        };

        var command = new CreateCourseCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var course = await context.RehabilitationCourses
            .FirstOrDefaultAsync(c => c.PatientId == patient.Id);
        
        course.Should().NotBeNull();
        course!.FormType.Should().Be(RehabFormType.Mobile);
        course.AssignedMobileBrigadeId.Should().Be(brigade.Id);
    }

    [Fact]
    public async Task Handle_MobileFormWithInvalidBrigade_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateCourseCommandHandler(context, _loggerMock.Object);

        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var dto = new CreateCourseDto
        {
            PatientId = patient.Id,
            FormType = RehabFormType.Mobile,
            StartDate = DateTime.UtcNow,
            AssignedMobileBrigadeId = Guid.NewGuid(), // Несуществующая бригада
        };

        var command = new CreateCourseCommand(dto);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            handler.Handle(command, CancellationToken.None));
    }
}


