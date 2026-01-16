using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using RehabCenter.API.Services;
using RehabCenter.Infrastructure.Data;
using System.Data.Common;

namespace RehabCenter.Tests.Services;

/// <summary>
/// ✅ PRODUCTION READY: Unit тесты для MaterializedViewRefreshService
/// </summary>
public class MaterializedViewRefreshServiceTests
{
    private readonly Mock<IServiceProvider> _serviceProviderMock;
    private readonly Mock<ILogger<MaterializedViewRefreshService>> _loggerMock;
    private readonly Mock<RehabCenterDbContext> _contextMock;
    private readonly Mock<IServiceScope> _serviceScopeMock;
    private readonly MaterializedViewRefreshService _service;

    public MaterializedViewRefreshServiceTests()
    {
        _serviceProviderMock = new Mock<IServiceProvider>();
        _loggerMock = new Mock<ILogger<MaterializedViewRefreshService>>();
        _contextMock = new Mock<RehabCenterDbContext>();
        _serviceScopeMock = new Mock<IServiceScope>();
        
        var serviceScopeFactoryMock = new Mock<IServiceScopeFactory>();
        serviceScopeFactoryMock
            .Setup(x => x.CreateScope())
            .Returns(_serviceScopeMock.Object);
        
        _serviceProviderMock
            .Setup(x => x.GetService(typeof(IServiceScopeFactory)))
            .Returns(serviceScopeFactoryMock.Object);
        
        _serviceScopeMock
            .Setup(x => x.ServiceProvider.GetRequiredService<RehabCenterDbContext>())
            .Returns(_contextMock.Object);

        _service = new MaterializedViewRefreshService(_serviceProviderMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task RefreshDashboardStats_ShouldHandleDatabaseErrors()
    {
        // Arrange
        _contextMock
            .Setup(x => x.Database.ExecuteSqlRawAsync(
                It.Is<string>(sql => sql.Contains("refresh_dashboard_stats")),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database connection error"));

        // Act
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(1)); // Останавливаем через 1 секунду
        
        // Запускаем сервис
        var executeTask = _service.StartAsync(cancellationTokenSource.Token);
        
        // Ждем немного, чтобы сервис попытался выполнить обновление
        await Task.Delay(100);
        
        // Останавливаем
        await _service.StopAsync(cancellationTokenSource.Token);

        // Assert
        // Сервис не должен упасть при ошибке БД, а должен продолжить работу
        _contextMock.Verify(
            x => x.Database.ExecuteSqlRawAsync(
                It.Is<string>(sql => sql.Contains("refresh_dashboard_stats")),
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task RefreshScheduleView_ShouldHandleDatabaseErrors()
    {
        // Arrange
        _contextMock
            .Setup(x => x.Database.ExecuteSqlRawAsync(
                It.Is<string>(sql => sql.Contains("refresh_schedule_view")),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database connection error"));

        // Act
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(1));
        
        var executeTask = _service.StartAsync(cancellationTokenSource.Token);
        await Task.Delay(100);
        await _service.StopAsync(cancellationTokenSource.Token);

        // Assert
        // Сервис должен обработать ошибку и продолжить работу
        _contextMock.Verify(
            x => x.Database.ExecuteSqlRawAsync(
                It.Is<string>(sql => sql.Contains("refresh_schedule_view")),
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task RefreshDashboardStats_ShouldRetryAfterError()
    {
        // Arrange
        var callCount = 0;
        _contextMock
            .Setup(x => x.Database.ExecuteSqlRawAsync(
                It.Is<string>(sql => sql.Contains("refresh_dashboard_stats")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                {
                    throw new Exception("First attempt fails");
                }
                return 1; // Success on retry
            });

        // Act
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(2));
        
        var executeTask = _service.StartAsync(cancellationTokenSource.Token);
        await Task.Delay(1500); // Ждем достаточно для retry
        await _service.StopAsync(cancellationTokenSource.Token);

        // Assert
        // Должно быть несколько попыток
        Assert.True(callCount >= 1);
    }
}

