using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RehabCenter.Application.Services;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Core.Exceptions;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Services;

/// <summary>
/// Unit-тесты для EncounterSyncService
/// V3.0: Тестирование BusinessRuleException
/// </summary>
public class EncounterSyncServiceTests : IDisposable
{
    private readonly RehabCenterDbContext _context;
    private readonly EncounterSyncService _service;
    private readonly Mock<ILogger<EncounterSyncService>> _loggerMock;

    public EncounterSyncServiceTests()
    {
        var options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new RehabCenterDbContext(options);
        _loggerMock = new Mock<ILogger<EncounterSyncService>>();
        _service = new EncounterSyncService(_context, _loggerMock.Object);
    }

    [Fact]
    public async Task SyncCancellationAsync_ShouldThrowBusinessRuleException_WhenSignedDocumentsExist()
    {
        // Arrange
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Пациент",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male
        };
        _context.Patients.Add(patient);

        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            DateOfBirth = new DateTime(1975, 1, 1),
            Gender = Gender.Male,
            Position = "Врач-терапевт",
            HireDate = DateTime.UtcNow,
            IsActive = true
        };
        _context.Staff.Add(staff);

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            StaffId = staff.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(-1),
            Status = AppointmentStatus.Completed
        };
        _context.Appointments.Add(appointment);

        var encounter = new Encounter
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            StaffId = staff.Id,
            AppointmentId = appointment.Id,
            StartTime = appointment.ScheduledDateTime,
            Type = EncounterType.Visit,
            Class = EncounterClass.Ambulatory,
            Status = EncounterStatus.Completed
        };
        _context.Encounters.Add(encounter);

        var document = new ClinicalDocument
        {
            Id = Guid.NewGuid(),
            EncounterId = encounter.Id,
            Title = "Осмотр терапевта",
            DocumentType = ClinicalDocumentType.SOAPNote,
            StructuredData = System.Text.Json.JsonSerializer.Serialize(new { content = "Пациент осмотрен" }),
            IsSigned = true, // ⚠️ Документ подписан!
            SignedAt = DateTime.UtcNow,
            SignedByStaffId = staff.Id
        };
        _context.ClinicalDocuments.Add(document);

        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await _service.SyncCancellationAsync(
                appointment.Id,
                "Тестовая отмена",
                CancellationToken.None));
    }

    [Fact]
    public async Task SyncCancellationAsync_ShouldSucceed_WhenNoSignedDocuments()
    {
        // Arrange
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Пациент",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male
        };
        _context.Patients.Add(patient);

        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            DateOfBirth = new DateTime(1975, 1, 1),
            Gender = Gender.Male,
            Position = "Врач-терапевт",
            HireDate = DateTime.UtcNow,
            IsActive = true
        };
        _context.Staff.Add(staff);

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            StaffId = staff.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            Status = AppointmentStatus.Scheduled
        };
        _context.Appointments.Add(appointment);

        var encounter = new Encounter
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            StaffId = staff.Id,
            AppointmentId = appointment.Id,
            StartTime = appointment.ScheduledDateTime,
            Type = EncounterType.Visit,
            Class = EncounterClass.Ambulatory,
            Status = EncounterStatus.Scheduled
        };
        _context.Encounters.Add(encounter);

        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SyncCancellationAsync(
            appointment.Id,
            "Тестовая отмена",
            CancellationToken.None);

        // Assert
        Assert.True(result.CanCancel);
        var updatedEncounter = await _context.Encounters.FindAsync(encounter.Id);
        Assert.Equal(EncounterStatus.Cancelled, updatedEncounter!.Status);
    }

    [Fact]
    public async Task SyncUpdateAsync_ShouldThrowBusinessRuleException_WhenSignedDocumentsExist()
    {
        // Arrange
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Пациент",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male
        };
        _context.Patients.Add(patient);

        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            DateOfBirth = new DateTime(1975, 1, 1),
            Gender = Gender.Male,
            Position = "Врач-терапевт",
            HireDate = DateTime.UtcNow,
            IsActive = true
        };
        _context.Staff.Add(staff);

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            StaffId = staff.Id,
            ScheduledDateTime = DateTime.UtcNow.AddDays(-1),
            Status = AppointmentStatus.Completed
        };
        _context.Appointments.Add(appointment);

        var encounter = new Encounter
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            StaffId = staff.Id,
            AppointmentId = appointment.Id,
            StartTime = appointment.ScheduledDateTime,
            Type = EncounterType.Visit,
            Class = EncounterClass.Ambulatory,
            Status = EncounterStatus.Completed
        };
        _context.Encounters.Add(encounter);

        var document = new ClinicalDocument
        {
            Id = Guid.NewGuid(),
            EncounterId = encounter.Id,
            Title = "Осмотр терапевта",
            DocumentType = ClinicalDocumentType.SOAPNote,
            StructuredData = System.Text.Json.JsonSerializer.Serialize(new { content = "Пациент осмотрен" }),
            IsSigned = true, // ⚠️ Документ подписан!
            SignedAt = DateTime.UtcNow,
            SignedByStaffId = staff.Id
        };
        _context.ClinicalDocuments.Add(document);

        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<BusinessRuleException>(
            async () => await _service.SyncUpdateAsync(
                appointment.Id,
                DateTime.UtcNow.AddDays(2),
                null,
                CancellationToken.None));
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}







