using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using DotNetCore.CAP;
using RehabCenter.API.Controllers;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace RehabCenter.Tests.Controllers;

/// <summary>
/// ✅ PRODUCTION READY: Unit тесты для AsyncOperationsController
/// </summary>
public class AsyncOperationsControllerTests
{
    private readonly Mock<ICapPublisher> _capPublisherMock;
    private readonly Mock<ILogger<AsyncOperationsController>> _loggerMock;
    private readonly Mock<RehabCenterDbContext> _contextMock;
    private readonly AsyncOperationsController _controller;

    public AsyncOperationsControllerTests()
    {
        _capPublisherMock = new Mock<ICapPublisher>();
        _loggerMock = new Mock<ILogger<AsyncOperationsController>>();
        _contextMock = new Mock<RehabCenterDbContext>();

        _controller = new AsyncOperationsController(
            _capPublisherMock.Object,
            _loggerMock.Object,
            _contextMock.Object);

        // Настраиваем User для контроллера
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, "test-user")
        };
        var identity = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);
        _controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
            {
                User = principal
            }
        };
    }

    [Fact]
    public async Task ExportToCsvAsync_ShouldReturn202Accepted()
    {
        // Arrange
        var request = new ExportCsvRequest("operational", DateTime.UtcNow.AddDays(-30), DateTime.UtcNow);
        
        _capPublisherMock
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.ExportToCsvAsync(request);

        // Assert
        var acceptedResult = Assert.IsType<AcceptedObjectResult>(result);
        Assert.Equal(202, acceptedResult.StatusCode);
        
        var response = acceptedResult.Value;
        Assert.NotNull(response);
        
        // Проверяем наличие jobId
        var jobIdProperty = response.GetType().GetProperty("jobId");
        Assert.NotNull(jobIdProperty);
        
        _capPublisherMock.Verify(
            x => x.PublishAsync(
                "report.export.csv",
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportToCsvAsync_ShouldReturnJobId()
    {
        // Arrange
        var request = new ExportCsvRequest("operational");
        
        _capPublisherMock
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.ExportToCsvAsync(request);

        // Assert
        var acceptedResult = Assert.IsType<AcceptedObjectResult>(result);
        var response = acceptedResult.Value;
        
        // Используем рефлексию для проверки jobId
        var jobIdProperty = response!.GetType().GetProperty("jobId");
        var jobId = jobIdProperty!.GetValue(response);
        
        Assert.NotNull(jobId);
        Assert.IsType<Guid>(jobId);
    }

    [Fact]
    public async Task ImportCsvAsync_ShouldReturn202Accepted()
    {
        // Arrange
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("test.csv");
        fileMock.Setup(f => f.Length).Returns(1024);
        fileMock.Setup(f => f.OpenReadStream()).Returns(new System.IO.MemoryStream());
        
        _capPublisherMock
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.ImportCsvAsync(fileMock.Object, "non-stationary-children");

        // Assert
        var acceptedResult = Assert.IsType<AcceptedObjectResult>(result);
        Assert.Equal(202, acceptedResult.StatusCode);
    }

    [Fact]
    public async Task SignDocumentAsync_ShouldReturn202Accepted()
    {
        // Arrange
        var documentId = Guid.NewGuid();
        var request = new SignDocumentRequest(
            "certificate-thumbprint",
            "password",
            "reason",
            "location");

        _capPublisherMock
            .Setup(x => x.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.SignDocumentAsync(documentId, request);

        // Assert
        var acceptedResult = Assert.IsType<AcceptedObjectResult>(result);
        Assert.Equal(202, acceptedResult.StatusCode);
        
        _capPublisherMock.Verify(
            x => x.PublishAsync(
                "document.sign",
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SyncToEGISZAsync_ShouldReturn202Accepted()
    {
        // Arrange
        var request = new SyncEGISZRequest("Patient", Guid.NewGuid());
        
        // Hangfire BackgroundJob.Enqueue не требует настройки для unit теста
        // В реальном тесте можно использовать мок Hangfire

        // Act
        var result = await _controller.SyncToEGISZAsync(request);

        // Assert
        var acceptedResult = Assert.IsType<AcceptedObjectResult>(result);
        Assert.Equal(202, acceptedResult.StatusCode);
        
        var response = acceptedResult.Value;
        var jobIdProperty = response!.GetType().GetProperty("jobId");
        Assert.NotNull(jobIdProperty);
    }
}

