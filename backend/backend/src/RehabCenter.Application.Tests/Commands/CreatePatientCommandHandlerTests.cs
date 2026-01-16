using FluentAssertions;
using Moq;
using RehabCenter.Application.Commands;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Services.Interfaces;
using Xunit;

namespace RehabCenter.Application.Tests.Commands;

/// <summary>
/// Unit тесты для CreatePatientCommandHandler
/// </summary>
public class CreatePatientCommandHandlerTests
{
    private readonly Mock<IPatientService> _patientServiceMock;
    private readonly CreatePatientCommandHandler _handler;

    public CreatePatientCommandHandlerTests()
    {
        _patientServiceMock = new Mock<IPatientService>();
        _handler = new CreatePatientCommandHandler(_patientServiceMock.Object);
    }

    [Fact]
    public async Task Handle_ValidDto_ReturnsPatientDto()
    {
        // Arrange
        var dto = new CreatePatientDto
        {
            FirstName = "Иван",
            LastName = "Иванов",
            MiddleName = "Иванович",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Core.Enums.Gender.Male,
            Phone = "+7-999-123-45-67",
            Email = "ivan@example.com",
        };

        var command = new CreatePatientCommand(dto);
        var expectedPatientDto = new PatientDto
        {
            Id = Guid.NewGuid(),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            MiddleName = dto.MiddleName,
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            Phone = dto.Phone,
            Email = dto.Email,
        };

        _patientServiceMock
            .Setup(x => x.CreateAsync(It.IsAny<CreatePatientDto>()))
            .ReturnsAsync(expectedPatientDto);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(expectedPatientDto);
        _patientServiceMock.Verify(x => x.CreateAsync(It.Is<CreatePatientDto>(d => 
            d.FirstName == dto.FirstName &&
            d.LastName == dto.LastName &&
            d.Phone == dto.Phone)), Times.Once);
    }

    [Fact]
    public async Task Handle_NullDto_ThrowsException()
    {
        // Arrange
        var command = new CreatePatientCommand(null!);
        
        _patientServiceMock
            .Setup(x => x.CreateAsync(It.IsAny<CreatePatientDto>()))
            .ThrowsAsync(new ArgumentNullException(nameof(CreatePatientDto)));

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => 
            _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ServiceThrowsException_PropagatesException()
    {
        // Arrange
        var dto = new CreatePatientDto
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Core.Enums.Gender.Male,
        };

        var command = new CreatePatientCommand(dto);
        var expectedException = new InvalidOperationException("Patient already exists");

        _patientServiceMock
            .Setup(x => x.CreateAsync(It.IsAny<CreatePatientDto>()))
            .ThrowsAsync(expectedException);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _handler.Handle(command, CancellationToken.None));
        
        exception.Should().Be(expectedException);
    }
}


