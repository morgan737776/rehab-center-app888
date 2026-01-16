using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Services;

/// <summary>
/// Unit-тесты для DrugInteractionService
/// V3.0: Тестирование проверки взаимодействий с CurrentMedications из ЕМК
/// </summary>
public class DrugInteractionServiceTests : IDisposable
{
    private readonly RehabCenterDbContext _context;
    private readonly DrugInteractionService _service;
    private readonly Mock<ILogger<DrugInteractionService>> _loggerMock;
    private readonly Mock<INotificationService> _notificationServiceMock;

    public DrugInteractionServiceTests()
    {
        var options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new RehabCenterDbContext(options);
        _loggerMock = new Mock<ILogger<DrugInteractionService>>();
        _notificationServiceMock = new Mock<INotificationService>();
        _service = new DrugInteractionService(_context, _loggerMock.Object, _notificationServiceMock.Object);
    }

    [Fact]
    public async Task CheckInteractionsAsync_ShouldDetectInteraction_FromCurrentMedications()
    {
        // Arrange
        var warfarin = new Drug
        {
            Id = Guid.NewGuid(),
            Name = "Варфарин",
            InternationalName = "Warfarin",
            IsActive = true
        };
        _context.Drugs.Add(warfarin);

        var aspirin = new Drug
        {
            Id = Guid.NewGuid(),
            Name = "Аспирин",
            InternationalName = "Aspirin",
            IsActive = true
        };
        _context.Drugs.Add(aspirin);

        var interaction = new DrugInteraction
        {
            Id = Guid.NewGuid(),
            Drug1Id = warfarin.Id,
            Drug2Id = aspirin.Id,
            SeverityLevel = "Критическое",
            Description = "Риск кровотечений",
            ClinicalSignificance = "Критическое взаимодействие",
            RequiresMonitoring = true,
            CanBeTakenTogetherWithAdjustment = false
        };
        _context.DrugInteractions.Add(interaction);

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Пациент",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Core.Enums.Gender.Male,
            CurrentMedications = "Варфарин" // ⚠️ Пациент принимает Варфарин из ЕМК
        };
        _context.Patients.Add(patient);

        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CheckInteractionsAsync(
            aspirin.Id,
            patient.Id,
            CancellationToken.None);

        // Assert
        Assert.True(result.HasInteractions);
        Assert.True(result.HasCriticalInteractions);
        Assert.False(result.CanPrescribeTogether);
        Assert.Single(result.Interactions);
    }

    [Fact]
    public async Task CheckInteractionsAsync_ShouldReturnNoInteractions_WhenNoMedications()
    {
        // Arrange
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Пациент",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Core.Enums.Gender.Male,
            CurrentMedications = null // Нет лекарств
        };
        _context.Patients.Add(patient);

        var drug = new Drug
        {
            Id = Guid.NewGuid(),
            Name = "Аспирин",
            IsActive = true
        };
        _context.Drugs.Add(drug);

        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CheckInteractionsAsync(
            drug.Id,
            patient.Id,
            CancellationToken.None);

        // Assert
        Assert.False(result.HasInteractions);
        Assert.False(result.HasCriticalInteractions);
        Assert.True(result.CanPrescribeTogether);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}







