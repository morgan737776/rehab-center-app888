using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RehabCenter.Application.Commands;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Commands;

/// <summary>
/// Unit тесты для CreateStaffCommandHandler
/// </summary>
public class CreateStaffCommandHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;
    private readonly Mock<ILogger<CreateStaffCommandHandler>> _loggerMock;

    public CreateStaffCommandHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
        
        _loggerMock = new Mock<ILogger<CreateStaffCommandHandler>>();
    }

    [Fact]
    public async Task Handle_ValidDto_CreatesStaff()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateStaffCommandHandler(context, _loggerMock.Object);

        var dto = new CreateStaffDto
        {
            FirstName = "Анна",
            LastName = "Петрова",
            MiddleName = "Сергеевна",
            DateOfBirth = new DateTime(1985, 5, 15),
            Gender = (int)Gender.Female,
            Phone = "+7-999-555-12-34",
            Email = "anna@example.com",
            Address = "Москва, ул. Примерная, д. 1",
            Position = "Врач-реабилитолог",
            Specialization = "Неврология",
            Qualifications = "Высшее медицинское образование",
            HireDate = DateTime.UtcNow,
        };

        var command = new CreateStaffCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var staff = await context.Staff.FirstOrDefaultAsync(s => s.Email == dto.Email);
        staff.Should().NotBeNull();
        staff!.FirstName.Should().Be(dto.FirstName);
        staff.LastName.Should().Be(dto.LastName);
        staff.Position.Should().Be(dto.Position);
        staff.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_MinimalDto_CreatesStaffWithDefaults()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new CreateStaffCommandHandler(context, _loggerMock.Object);

        var dto = new CreateStaffDto
        {
            FirstName = "Петр",
            LastName = "Сидоров",
            DateOfBirth = new DateTime(1990, 1, 1),
            Gender = (int)Gender.Male,
            Phone = "+7-999-111-22-33",
            Position = "Медицинская сестра",
            HireDate = null, // Должно быть установлено в UtcNow
        };

        var command = new CreateStaffCommand(dto);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        
        var staff = await context.Staff.FirstOrDefaultAsync(s => s.Phone == dto.Phone);
        staff.Should().NotBeNull();
        staff!.HireDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        staff.IsActive.Should().BeTrue();
    }
}


