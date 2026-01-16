using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.DTOs.Schedule;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.API.Tests.Integration;

/// <summary>
/// Integration тесты для AppointmentsController
/// </summary>
public class AppointmentsControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly RehabCenterDbContext _context;
    private readonly IServiceScope _scope;

    public AppointmentsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
    }

    [Fact]
    public async Task POST_Appointments_ValidDto_ReturnsCreated()
    {
        // Arrange
        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        _context.Patients.Add(patient);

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
        _context.Staff.Add(staff);

        var service = new Service
        {
            Name = "Физиотерапия",
            Description = "Лечебная физическая культура",
            DurationMinutes = 60,
            Price = 1500,
        };
        _context.Services.Add(service);

        await _context.SaveChangesAsync();

        var dto = new CreateAppointmentWithResourcesDto
        {
            PatientId = patient.Id,
            StaffId = staff.Id,
            ServiceId = service.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            DurationMinutes = 60,
            FormType = RehabFormType.Outpatient,
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/appointments", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var appointment = await response.Content.ReadFromJsonAsync<object>();
        appointment.Should().NotBeNull();
    }

    [Fact]
    public async Task GET_Appointments_ValidId_ReturnsOk()
    {
        // Arrange
        var patient = new Patient
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
        };
        _context.Patients.Add(patient);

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
        _context.Staff.Add(staff);

        var service = new Service
        {
            Name = "Услуга",
            DurationMinutes = 60,
            Price = 1000,
        };
        _context.Services.Add(service);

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
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync($"/api/appointments/{appointment.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _scope.Dispose();
        _client.Dispose();
    }
}


