using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.Commands;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.API.Tests.Integration;

/// <summary>
/// Integration тесты для RehabilitationCoursesController
/// </summary>
public class RehabilitationCoursesControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly RehabCenterDbContext _context;
    private readonly IServiceScope _scope;

    public RehabilitationCoursesControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
    }

    [Fact]
    public async Task POST_RehabilitationCourses_ValidDto_ReturnsCreated()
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
        await _context.SaveChangesAsync();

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

        // Act
        var response = await _client.PostAsJsonAsync("/api/rehabilitation-courses", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var course = await response.Content.ReadFromJsonAsync<object>();
        course.Should().NotBeNull();
    }

    [Fact]
    public async Task GET_RehabilitationCourses_ValidId_ReturnsOk()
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

        var course = new RehabilitationCourse
        {
            PatientId = patient.Id,
            FormType = RehabFormType.Outpatient,
            Status = CourseStatus.Active,
            StartDate = DateTime.UtcNow,
            PlannedEndDate = DateTime.UtcNow.AddDays(30),
            Diagnosis = "Посттравматическая реабилитация",
        };
        _context.RehabilitationCourses.Add(course);
        await _context.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync($"/api/rehabilitation-courses/{course.Id}");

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


