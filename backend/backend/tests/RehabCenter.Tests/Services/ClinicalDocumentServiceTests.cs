using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Tests.Services;

/// <summary>
/// Unit-тесты для ClinicalDocumentService
/// </summary>
public class ClinicalDocumentServiceTests : IDisposable
{
    private readonly RehabCenterDbContext _context;
    private readonly Mock<ILogger<ClinicalDocumentService>> _loggerMock;
    private readonly Mock<IAuditService> _auditServiceMock;
    private readonly Mock<IDigitalSignatureService> _digitalSignatureServiceMock;
    private readonly ClinicalDocumentService _service;

    public ClinicalDocumentServiceTests()
    {
        // Создаем In-Memory базу данных для тестов
        var options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new RehabCenterDbContext(options);
        _loggerMock = new Mock<ILogger<ClinicalDocumentService>>();
        _auditServiceMock = new Mock<IAuditService>();
        _digitalSignatureServiceMock = new Mock<IDigitalSignatureService>();

        // Настройка моков
        _auditServiceMock
            .Setup(x => x.LogActionAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, object>>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Создаем простой мок для IMapper
        var mapperMock = new Mock<IMapper>();
        mapperMock
            .Setup(x => x.Map<ClinicalDocumentDto>(It.IsAny<ClinicalDocument>()))
            .Returns((ClinicalDocument doc) => new ClinicalDocumentDto
            {
                Id = doc.Id,
                EncounterId = doc.EncounterId,
                StaffId = doc.StaffId,
                Title = doc.Title,
                DocumentType = doc.DocumentType,
                ExaminationDate = doc.ExaminationDate,
                IsSigned = doc.IsSigned,
                SignedAt = doc.SignedAt
            });

        _service = new ClinicalDocumentService(
            _context,
            mapperMock.Object,
            _loggerMock.Object,
            _auditServiceMock.Object,
            _digitalSignatureServiceMock.Object,
            null); // ICapPublisher - опционально
    }

    [Fact]
    public async Task SignDocument_ShouldCreateMedicalHistoryEntry()
    {
        // Arrange
        var patientId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var encounterId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var signedByStaffId = Guid.NewGuid();

        // Создаем тестовые данные
        var patient = new Patient
        {
            Id = patientId,
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.Patients.Add(patient);

        var staff = new Staff
        {
            Id = staffId,
            FirstName = "Доктор",
            LastName = "Врач",
            Position = "Врач-терапевт",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Staff.Add(staff);

        var signedByStaff = new Staff
        {
            Id = signedByStaffId,
            FirstName = "Подписывающий",
            LastName = "Врач",
            Position = "Врач-терапевт",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Staff.Add(signedByStaff);

        var encounter = new Encounter
        {
            Id = encounterId,
            PatientId = patientId,
            StaffId = staffId,
            StartTime = DateTime.UtcNow,
            Type = EncounterType.Visit,
            Status = EncounterStatus.InProgress,
            Class = EncounterClass.Ambulatory,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.Encounters.Add(encounter);

        var document = new ClinicalDocument
        {
            Id = documentId,
            EncounterId = encounterId,
            StaffId = staffId,
            Title = "Первичный осмотр",
            DocumentType = ClinicalDocumentType.SOAPNote,
            ExaminationDate = DateTime.UtcNow,
            StructuredData = "{}",
            TextContent = "Текст документа",
            PrimaryDiagnosisICD10 = "I20.9",
            PrimaryDiagnosisDescription = "Стенокардия неуточненная",
            BloodPressureSystolic = 120,
            BloodPressureDiastolic = 80,
            HeartRate = 72,
            Temperature = 36.6m,
            VersionNumber = 1,
            IsCurrentVersion = true,
            IsSigned = false,
            CreatedByStaffId = staffId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.ClinicalDocuments.Add(document);

        await _context.SaveChangesAsync();

        var signDto = new SignClinicalDocumentDto
        {
            DocumentId = documentId,
            SignedByStaffId = signedByStaffId
        };

        // Act
        await _service.SignAsync(signDto);

        // Assert
        // Проверяем, что документ подписан
        var signedDocument = await _context.ClinicalDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId);
        
        Assert.NotNull(signedDocument);
        Assert.True(signedDocument.IsSigned);
        Assert.NotNull(signedDocument.SignedAt);
        Assert.Equal(signedByStaffId, signedDocument.SignedByStaffId);

        // Проверяем, что создана запись в истории болезни
        var medicalHistoryEntry = await _context.MedicalHistoryEntries
            .FirstOrDefaultAsync(e => e.RelatedDocumentId == documentId);

        Assert.NotNull(medicalHistoryEntry);
        Assert.Equal(patientId, medicalHistoryEntry.PatientId);
        Assert.Equal("progress_note", medicalHistoryEntry.EntryType);
        Assert.Equal("Клинический документ: Первичный осмотр", medicalHistoryEntry.Title);
        Assert.Equal(documentId, medicalHistoryEntry.RelatedDocumentId);
        Assert.Equal(signedByStaffId, medicalHistoryEntry.CreatedByStaffId);
        Assert.Equal("ClinicalDocument", medicalHistoryEntry.Category);
        Assert.NotNull(medicalHistoryEntry.VitalSignsJson); // Витальные показатели должны быть извлечены
        Assert.Contains("bloodPressure", medicalHistoryEntry.VitalSignsJson);
        Assert.Contains("heartRate", medicalHistoryEntry.VitalSignsJson);
        Assert.Contains("temperature", medicalHistoryEntry.VitalSignsJson);

        // Проверяем, что вызван аудит
        _auditServiceMock.Verify(
            x => x.LogActionAsync(
                signedByStaffId.ToString(),
                "Sign",
                nameof(ClinicalDocument),
                documentId.ToString(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, object>>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SignDocument_ShouldNotCreateMedicalHistoryEntry_WhenEncounterNotFound()
    {
        // Arrange
        var documentId = Guid.NewGuid();
        var signedByStaffId = Guid.NewGuid();

        var signedByStaff = new Staff
        {
            Id = signedByStaffId,
            FirstName = "Подписывающий",
            LastName = "Врач",
            Position = "Врач-терапевт",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Staff.Add(signedByStaff);

        // Создаем документ с несуществующим EncounterId
        var document = new ClinicalDocument
        {
            Id = documentId,
            EncounterId = Guid.NewGuid(), // Несуществующий Encounter
            StaffId = Guid.NewGuid(),
            Title = "Тестовый документ",
            DocumentType = ClinicalDocumentType.SOAPNote,
            ExaminationDate = DateTime.UtcNow,
            StructuredData = "{}",
            VersionNumber = 1,
            IsCurrentVersion = true,
            IsSigned = false,
            CreatedByStaffId = signedByStaffId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.ClinicalDocuments.Add(document);

        await _context.SaveChangesAsync();

        var signDto = new SignClinicalDocumentDto
        {
            DocumentId = documentId,
            SignedByStaffId = signedByStaffId
        };

        // Act
        await _service.SignAsync(signDto);

        // Assert
        // Документ должен быть подписан
        var signedDocument = await _context.ClinicalDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId);
        
        Assert.NotNull(signedDocument);
        Assert.True(signedDocument.IsSigned);

        // Но запись в истории болезни НЕ должна быть создана (т.к. Encounter не найден)
        var medicalHistoryEntry = await _context.MedicalHistoryEntries
            .FirstOrDefaultAsync(e => e.RelatedDocumentId == documentId);

        Assert.Null(medicalHistoryEntry);
    }

    [Fact]
    public async Task SignFinalDocument_ShouldCompleteEncounter()
    {
        // Arrange
        var patientId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var encounterId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var signedByStaffId = Guid.NewGuid();

        // Создаем тестовые данные
        var patient = new Patient
        {
            Id = patientId,
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.Patients.Add(patient);

        var staff = new Staff
        {
            Id = staffId,
            FirstName = "Доктор",
            LastName = "Врач",
            Position = "Врач-терапевт",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Staff.Add(staff);

        var signedByStaff = new Staff
        {
            Id = signedByStaffId,
            FirstName = "Подписывающий",
            LastName = "Врач",
            Position = "Врач-терапевт",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Staff.Add(signedByStaff);

        var encounter = new Encounter
        {
            Id = encounterId,
            PatientId = patientId,
            StaffId = staffId,
            StartTime = DateTime.UtcNow.AddHours(-1),
            Type = EncounterType.Visit,
            Status = EncounterStatus.InProgress, // В процессе
            Class = EncounterClass.Ambulatory,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.Encounters.Add(encounter);

        // Создаем финальный документ (DischargeSummary)
        var document = new ClinicalDocument
        {
            Id = documentId,
            EncounterId = encounterId,
            StaffId = staffId,
            Title = "Выписной эпикриз",
            DocumentType = ClinicalDocumentType.DischargeSummary, // Финальный тип
            ExaminationDate = DateTime.UtcNow,
            StructuredData = "{}",
            TextContent = "Текст документа",
            VersionNumber = 1,
            IsCurrentVersion = true,
            IsSigned = false,
            CreatedByStaffId = staffId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.ClinicalDocuments.Add(document);

        await _context.SaveChangesAsync();

        // Создаем мок для IEncounterService
        var encounterServiceMock = new Mock<IEncounterService>();
        encounterServiceMock
            .Setup(x => x.CompleteAsync(
                encounterId,
                It.IsAny<DateTime?>(),
                signedByStaffId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, DateTime? endTime, Guid userId, CancellationToken ct) =>
            {
                // Обновляем Encounter в контексте
                encounter.Status = EncounterStatus.Completed;
                encounter.EndTime = endTime ?? DateTime.UtcNow;
                encounter.UpdatedAt = DateTime.UtcNow;
                return new EncounterDto
                {
                    Id = encounter.Id,
                    PatientId = encounter.PatientId,
                    Status = EncounterStatus.Completed,
                    EndTime = encounter.EndTime
                };
            });

        // Создаем сервис с моком EncounterService
        var mapperMock = new Mock<IMapper>();
        mapperMock
            .Setup(x => x.Map<ClinicalDocumentDto>(It.IsAny<ClinicalDocument>()))
            .Returns((ClinicalDocument doc) => new ClinicalDocumentDto
            {
                Id = doc.Id,
                EncounterId = doc.EncounterId,
                StaffId = doc.StaffId,
                Title = doc.Title,
                DocumentType = doc.DocumentType,
                ExaminationDate = doc.ExaminationDate,
                IsSigned = doc.IsSigned,
                SignedAt = doc.SignedAt
            });

        var serviceWithEncounterService = new ClinicalDocumentService(
            _context,
            mapperMock.Object,
            _loggerMock.Object,
            _auditServiceMock.Object,
            _digitalSignatureServiceMock.Object,
            null, // ICapPublisher
            encounterServiceMock.Object); // IEncounterService

        var signDto = new SignClinicalDocumentDto
        {
            DocumentId = documentId,
            SignedByStaffId = signedByStaffId
        };

        // Act
        await serviceWithEncounterService.SignAsync(signDto);

        // Assert
        // Проверяем, что документ подписан
        var signedDocument = await _context.ClinicalDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId);
        
        Assert.NotNull(signedDocument);
        Assert.True(signedDocument.IsSigned);

        // Проверяем, что Encounter завершен
        var completedEncounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId);
        
        Assert.NotNull(completedEncounter);
        Assert.Equal(EncounterStatus.Completed, completedEncounter.Status);
        Assert.NotNull(completedEncounter.EndTime);

        // Проверяем, что вызван EncounterService.CompleteAsync
        encounterServiceMock.Verify(
            x => x.CompleteAsync(
                encounterId,
                It.IsAny<DateTime?>(),
                signedByStaffId,
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Проверяем, что вызван аудит для автоматического завершения
        _auditServiceMock.Verify(
            x => x.LogActionAsync(
                signedByStaffId.ToString(),
                "AutoComplete",
                nameof(Encounter),
                encounterId.ToString(),
                It.Is<string>(d => d.Contains("automatically completed")),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, object>>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SignNonFinalDocument_ShouldNotCompleteEncounter()
    {
        // Arrange
        var encounterId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var signedByStaffId = Guid.NewGuid();

        var signedByStaff = new Staff
        {
            Id = signedByStaffId,
            FirstName = "Подписывающий",
            LastName = "Врач",
            Position = "Врач-терапевт",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Staff.Add(signedByStaff);

        var encounter = new Encounter
        {
            Id = encounterId,
            PatientId = Guid.NewGuid(),
            StaffId = Guid.NewGuid(),
            StartTime = DateTime.UtcNow.AddHours(-1),
            Type = EncounterType.Visit,
            Status = EncounterStatus.InProgress,
            Class = EncounterClass.Ambulatory,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.Encounters.Add(encounter);

        // Создаем НЕ финальный документ (SOAPNote)
        var document = new ClinicalDocument
        {
            Id = documentId,
            EncounterId = encounterId,
            StaffId = Guid.NewGuid(),
            Title = "Протокол осмотра",
            DocumentType = ClinicalDocumentType.SOAPNote, // НЕ финальный тип
            ExaminationDate = DateTime.UtcNow,
            StructuredData = "{}",
            VersionNumber = 1,
            IsCurrentVersion = true,
            IsSigned = false,
            CreatedByStaffId = signedByStaffId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.ClinicalDocuments.Add(document);

        await _context.SaveChangesAsync();

        var encounterServiceMock = new Mock<IEncounterService>();

        var mapperMock = new Mock<IMapper>();
        mapperMock
            .Setup(x => x.Map<ClinicalDocumentDto>(It.IsAny<ClinicalDocument>()))
            .Returns((ClinicalDocument doc) => new ClinicalDocumentDto
            {
                Id = doc.Id,
                EncounterId = doc.EncounterId,
                DocumentType = doc.DocumentType,
                IsSigned = doc.IsSigned
            });

        var serviceWithEncounterService = new ClinicalDocumentService(
            _context,
            mapperMock.Object,
            _loggerMock.Object,
            _auditServiceMock.Object,
            _digitalSignatureServiceMock.Object,
            null,
            encounterServiceMock.Object);

        var signDto = new SignClinicalDocumentDto
        {
            DocumentId = documentId,
            SignedByStaffId = signedByStaffId
        };

        // Act
        await serviceWithEncounterService.SignAsync(signDto);

        // Assert
        // Проверяем, что документ подписан
        var signedDocument = await _context.ClinicalDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId);
        
        Assert.NotNull(signedDocument);
        Assert.True(signedDocument.IsSigned);

        // Проверяем, что Encounter НЕ завершен
        var encounterAfterSign = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId);
        
        Assert.NotNull(encounterAfterSign);
        Assert.Equal(EncounterStatus.InProgress, encounterAfterSign.Status); // Остался InProgress

        // Проверяем, что EncounterService.CompleteAsync НЕ вызван
        encounterServiceMock.Verify(
            x => x.CompleteAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime?>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}

