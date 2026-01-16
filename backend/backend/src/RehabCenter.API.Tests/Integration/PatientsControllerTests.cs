using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.API.Tests.Integration;

/// <summary>
/// Integration тесты для PatientsController
/// </summary>
public class PatientsControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly RehabCenterDbContext _context;
    private readonly IServiceScope _scope;

    public PatientsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
    }

    [Fact]
    public async Task POST_Patients_ValidDto_ReturnsCreated()
    {
        // Arrange
        var dto = new CreatePatientDto
        {
            FirstName = "Иван",
            LastName = "Иванов",
            MiddleName = "Иванович",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
            Phone = "+7-999-123-45-67",
            Email = "ivan@example.com",
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/patients", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var patient = await response.Content.ReadFromJsonAsync<PatientDto>();
        patient.Should().NotBeNull();
        patient!.FirstName.Should().Be(dto.FirstName);
        patient.LastName.Should().Be(dto.LastName);
    }

    [Fact]
    public async Task GET_Patients_ValidId_ReturnsOk()
    {
        // Arrange
        var patient = new Patient
        {
            FirstName = "Петр",
            LastName = "Петров",
            DateOfBirth = new DateTime(1985, 1, 1),
            Gender = Gender.Male,
            Phone = "+7-999-555-12-34",
        };
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync($"/api/patients/{patient.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<PatientDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(patient.Id);
        result.FirstName.Should().Be(patient.FirstName);
    }

    [Fact]
    public async Task GET_Patients_InvalidId_ReturnsNotFound()
    {
        // Arrange
        var invalidId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/patients/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _scope.Dispose();
        _client.Dispose();
    }
}


