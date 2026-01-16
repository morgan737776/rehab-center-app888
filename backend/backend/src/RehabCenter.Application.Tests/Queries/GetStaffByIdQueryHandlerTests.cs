using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Queries;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Queries;

/// <summary>
/// Unit тесты для GetStaffByIdQueryHandler
/// </summary>
public class GetStaffByIdQueryHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;

    public GetStaffByIdQueryHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
    }

    [Fact]
    public async Task Handle_ValidId_ReturnsStaffObject()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetStaffByIdQueryHandler(context);

        var staff = new Staff
        {
            FirstName = "Анна",
            LastName = "Петрова",
            MiddleName = "Сергеевна",
            DateOfBirth = new DateTime(1985, 5, 15),
            Gender = Gender.Female,
            Phone = "+7-999-555-12-34",
            Email = "anna@example.com",
            Position = "Врач-реабилитолог",
            Specialization = "Неврология",
            HireDate = DateTime.UtcNow,
            IsActive = true,
        };
        context.Staff.Add(staff);
        await context.SaveChangesAsync();

        var query = new GetStaffByIdQuery(staff.Id);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        dynamic staffObj = result!;
        Assert.Equal(staff.Id, (Guid)staffObj.Id);
        Assert.Equal($"{staff.LastName} {staff.FirstName} {staff.MiddleName}".Trim(), staffObj.FullName.ToString());
        Assert.Equal(staff.Position, staffObj.Position.ToString());
        Assert.Equal(staff.Email, staffObj.Email.ToString());
    }

    [Fact]
    public async Task Handle_InvalidId_ReturnsNull()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetStaffByIdQueryHandler(context);

        var query = new GetStaffByIdQuery(Guid.NewGuid());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_DeletedStaff_ReturnsNull()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetStaffByIdQueryHandler(context);

        var staff = new Staff
        {
            FirstName = "Иван",
            LastName = "Иванов",
            DateOfBirth = new DateTime(1980, 1, 1),
            Gender = Gender.Male,
            Phone = "+7-999-111-22-33",
            Position = "Врач",
            HireDate = DateTime.UtcNow,
            IsActive = true,
            IsDeleted = true, // Помечен как удаленный
        };
        context.Staff.Add(staff);
        await context.SaveChangesAsync();

        var query = new GetStaffByIdQuery(staff.Id);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }
}


