using FluentAssertions;
using Moq;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Queries;
using RehabCenter.Application.Services.Interfaces;
using Xunit;

namespace RehabCenter.Application.Tests.Queries;

/// <summary>
/// Unit тесты для GetPatientByIdQueryHandler
/// </summary>
public class GetPatientByIdQueryHandlerTests
{
    private readonly Mock<IPatientService> _patientServiceMock;
    private readonly GetPatientByIdQueryHandler _handler;

    public GetPatientByIdQueryHandlerTests()
    {
        _patientServiceMock = new Mock<IPatientService>();
        _handler = new GetPatientByIdQueryHandler(_patientServiceMock.Object);
    }

    [Fact]
    public async Task Handle_ValidId_ReturnsPatientDto()
    {
        // Arrange
        var patientId = Guid.NewGuid();
        var query = new GetPatientByIdQuery(patientId);
        
        var expectedPatient = new PatientDto
        {
            Id = patientId,
            FirstName = "Иван",
            LastName = "Иванов",
            MiddleName = "Иванович",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Core.Enums.Gender.Male,
            Phone = "+7-999-123-45-67",
            Email = "ivan@example.com",
        };

        _patientServiceMock
            .Setup(x => x.GetByIdAsync(It.Is<Guid>(id => id == patientId)))
            .ReturnsAsync(expectedPatient);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(expectedPatient);
        _patientServiceMock.Verify(x => x.GetByIdAsync(patientId), Times.Once);
    }

    [Fact]
    public async Task Handle_InvalidId_ThrowsKeyNotFoundException()
    {
        // Arrange
        var patientId = Guid.NewGuid();
        var query = new GetPatientByIdQuery(patientId);

        _patientServiceMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .ThrowsAsync(new KeyNotFoundException($"Patient with ID {patientId} not found"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _handler.Handle(query, CancellationToken.None));
        
        exception.Message.Should().Contain(patientId.ToString());
    }
}


