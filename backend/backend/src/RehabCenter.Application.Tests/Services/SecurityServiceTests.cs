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
/// Unit-тесты для SecurityService
/// V3.0: Тестирование Break-Glass Access
/// </summary>
public class SecurityServiceTests : IDisposable
{
    private readonly RehabCenterDbContext _context;
    private readonly SecurityService _service;
    private readonly Mock<ILogger<SecurityService>> _loggerMock;
    private readonly Mock<IEmailService> _emailServiceMock;

    public SecurityServiceTests()
    {
        var options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new RehabCenterDbContext(options);
        _loggerMock = new Mock<ILogger<SecurityService>>();
        _emailServiceMock = new Mock<IEmailService>();
        _service = new SecurityService(_context, _loggerMock.Object, _emailServiceMock.Object);
    }

    [Fact]
    public async Task RequestEmergencyAccessAsync_ShouldCreateBreakGlassAccess()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            UserName = "testuser"
        };
        _context.Users.Add(user);

        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            UserId = user.Id,
            IsActive = true
        };
        _context.Staff.Add(staff);

        await _context.SaveChangesAsync();

        var resourceId = Guid.NewGuid();
        var resourceType = "Patient";
        var reason = "Экстренная ситуация";

        // Act
        var token = await _service.RequestEmergencyAccessAsync(
            staff.Id,
            resourceId,
            resourceType,
            reason,
            "127.0.0.1",
            "Test Agent",
            CancellationToken.None);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var access = await _context.BreakGlassAccesses
            .FirstOrDefaultAsync(a => a.AccessToken == token);

        Assert.NotNull(access);
        Assert.Equal(resourceId, access.ResourceId);
        Assert.Equal(resourceType, access.ResourceType);
        Assert.Equal(reason, access.Reason);
        Assert.True(access.IsActive);
        Assert.True(access.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task RequestEmergencyAccessAsync_ShouldThrow_WhenReasonIsEmpty()
    {
        // Arrange
        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            IsActive = true
        };
        _context.Staff.Add(staff);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await _service.RequestEmergencyAccessAsync(
                staff.Id,
                Guid.NewGuid(),
                "Patient",
                "", // Пустая причина
                null,
                null,
                CancellationToken.None));
    }

    [Fact]
    public async Task ValidateEmergencyAccessTokenAsync_ShouldReturnTrue_ForValidToken()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            UserName = "testuser"
        };
        _context.Users.Add(user);

        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            UserId = user.Id,
            IsActive = true
        };
        _context.Staff.Add(staff);
        await _context.SaveChangesAsync();

        var resourceId = Guid.NewGuid();
        var token = await _service.RequestEmergencyAccessAsync(
            staff.Id,
            resourceId,
            "Patient",
            "Тест",
            null,
            null,
            CancellationToken.None);

        // Act
        var isValid = await _service.ValidateEmergencyAccessTokenAsync(
            token,
            resourceId,
            "Patient",
            CancellationToken.None);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public async Task ValidateEmergencyAccessTokenAsync_ShouldReturnFalse_ForExpiredToken()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            UserName = "testuser"
        };
        _context.Users.Add(user);

        var staff = new Staff
        {
            Id = Guid.NewGuid(),
            LastName = "Тестов",
            FirstName = "Врач",
            UserId = user.Id,
            IsActive = true
        };
        _context.Staff.Add(staff);
        await _context.SaveChangesAsync();

        var resourceId = Guid.NewGuid();
        var token = await _service.RequestEmergencyAccessAsync(
            staff.Id,
            resourceId,
            "Patient",
            "Тест",
            null,
            null,
            CancellationToken.None);

        // Истекший токен
        var access = await _context.BreakGlassAccesses
            .FirstOrDefaultAsync(a => a.AccessToken == token);
        if (access != null)
        {
            access.ExpiresAt = DateTime.UtcNow.AddHours(-1); // Истек час назад
            await _context.SaveChangesAsync();
        }

        // Act
        var isValid = await _service.ValidateEmergencyAccessTokenAsync(
            token,
            resourceId,
            "Patient",
            CancellationToken.None);

        // Assert
        Assert.False(isValid);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}







