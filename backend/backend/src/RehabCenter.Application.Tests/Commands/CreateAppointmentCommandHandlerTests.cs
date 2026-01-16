using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RehabCenter.Application.Commands;
using RehabCenter.Application.DTOs.Schedule;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Commands;

/// <summary>
/// Unit тесты для CreateAppointmentCommandHandler
/// </summary>
public class CreateAppointmentCommandHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;
    private readonly Mock<ILogger<CreateAppointmentCommandHandler>> _loggerMock;

    public CreateAppointmentCommandHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
        
        _loggerMock = new Mock<ILogger<CreateAppointmentCommandHandler>>();
    }

    [Fact]
    public async Task Handle_ValidDto_CreatesAppointment()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateAppointmentCommandHandler(context, _loggerMock.Object);

        // Создаем необходимые сущности
        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);

        var staff = new Staff
        {
            FirstName = "Анна",
            LastName = "Петрова",
            DateOfBirth = new DateTime(1985, 1, 1),
            Gender = Gender.Female,
            Position = "Врач",
            Phone = "+7-999-123-45-67",
            HireDate = DateTime.UtcNow,
        };
        context.Staff.Add(staff);

        var service = new Service
        {
            Name = "Физиотерапия",
            Description = "Лечебная физическая культура",
            DurationMinutes = 60,
            Price = 1500,
        };
        context.Services.Add(service);

        await context.SaveChangesAsync();

        var dto = new CreateAppointmentWithResourcesDto
        {
            PatientId = patient.Id,
            StaffId = staff.Id,
            ServiceId = service.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            DurationMinutes = 60,
            FormType = RehabFormType.Outpatient,
        };

        var command = new CreateAppointmentCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var appointment = await context.Appointments
            .FirstOrDefaultAsync(a => a.PatientId == patient.Id && a.StaffId == staff.Id);
        
        appointment.Should().NotBeNull();
        appointment!.Status.Should().Be(AppointmentStatus.Scheduled);
        appointment.ScheduledDateTime.Should().BeCloseTo(dto.ScheduledDateTime, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Handle_PatientNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateAppointmentCommandHandler(context, _loggerMock.Object);

        var dto = new CreateAppointmentWithResourcesDto
        {
            PatientId = Guid.NewGuid(),
            StaffId = Guid.NewGuid(),
            ServiceId = Guid.NewGuid(),
            ScheduledDateTime = DateTime.UtcNow,
            DurationMinutes = 60,
        };

        var command = new CreateAppointmentCommand(dto);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithResources_CreatesAppointmentWithResources()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateAppointmentCommandHandler(context, _loggerMock.Object);

        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        context.Patients.Add(patient);

        var staff = new Staff
        {
            FirstName = "Анна",
            LastName = "Петрова",
            DateOfBirth = new DateTime(1985, 1, 1),
            Gender = Gender.Female,
            Position = "Врач",
            Phone = "+7-999-123-45-67",
            HireDate = DateTime.UtcNow,
        };
        context.Staff.Add(staff);

        var service = new Service { Name = "Услуга", DurationMinutes = 60, Price = 1000 };
        context.Services.Add(service);

        var resource = new Resource
        {
            Name = "Кабинет 101",
            ResourceType = ResourceType.Room,
            AvailabilityStatus = ResourceAvailabilityStatus.Available,
        };
        context.Resources.Add(resource);

        await context.SaveChangesAsync();

        var dto = new CreateAppointmentWithResourcesDto
        {
            PatientId = patient.Id,
            StaffId = staff.Id,
            ServiceId = service.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            DurationMinutes = 60,
            FormType = RehabFormType.Outpatient,
            Resources = new List<AppointmentResourceRequestDto>
            {
                new AppointmentResourceRequestDto
                {
                    ResourceId = resource.Id,
                    Role = "Primary",
                }
            }
        };

        var command = new CreateAppointmentCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var appointment = await context.Appointments
            .Include(a => a.AppointmentResources)
            .FirstOrDefaultAsync(a => a.PatientId == patient.Id);
        
        appointment.Should().NotBeNull();
        appointment!.AppointmentResources.Should().HaveCount(1);
    }
}


