using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.API.Tests.Integration;

/// <summary>
/// Integration тесты для BedsController
/// </summary>
public class BedsControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly RehabCenterDbContext _context;
    private readonly IServiceScope _scope;

    public BedsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
    }

    [Fact]
    public async Task PUT_Beds_Assign_ValidRequest_ReturnsOk()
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

        var ward = new Ward
        {
            Name = "Палата 101",
            Floor = "1",
            Capacity = 4,
        };
        _context.Wards.Add(ward);

        var bed = new Bed
        {
            WardId = ward.Id,
            BedNumber = "101-1",
            Status = BedStatus.Available,
        };
        _context.Beds.Add(bed);

        await _context.SaveChangesAsync();

        var request = new
        {
            PatientId = patient.Id,
            AdmissionDate = DateTime.UtcNow,
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/beds/{bed.Id}/assign", request);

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


