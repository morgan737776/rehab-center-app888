using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Queries;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Queries;

/// <summary>
/// Unit тесты для GetAppointmentByIdQueryHandler
/// </summary>
public class GetAppointmentByIdQueryHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;

    public GetAppointmentByIdQueryHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
    }

    [Fact]
    public async Task Handle_ValidId_ReturnsAppointmentObject()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetAppointmentByIdQueryHandler(context);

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

        var appointment = new Appointment
        {
            PatientId = patient.Id,
            StaffId = staff.Id,
            ServiceId = service.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            DurationMinutes = 60,
            Status = AppointmentStatus.Scheduled,
            FormType = RehabFormType.Outpatient,
        };
        context.Appointments.Add(appointment);
        await context.SaveChangesAsync();

        var query = new GetAppointmentByIdQuery(appointment.Id);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        dynamic appointmentObj = result!;
        Assert.Equal(appointment.Id, (Guid)appointmentObj.Id);
        Assert.Equal(patient.Id, (Guid)appointmentObj.PatientId);
        Assert.Equal(staff.Id, (Guid)appointmentObj.StaffId);
        Assert.Equal(service.Id, (Guid)appointmentObj.ServiceId);
        Assert.Equal(service.Name, appointmentObj.ServiceName.ToString());
    }

    [Fact]
    public async Task Handle_InvalidId_ReturnsNull()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetAppointmentByIdQueryHandler(context);

        var query = new GetAppointmentByIdQuery(Guid.NewGuid());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }
}


