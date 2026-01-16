using Xunit;
using Moq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services;
using System.IO;
using System.Text;

namespace RehabCenter.Tests.Services;

public class FileStorageServiceTests
{
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<ILogger<FileStorageService>> _loggerMock;
    private readonly FileStorageService _fileStorageService;

    public FileStorageServiceTests()
    {
        _configurationMock = new Mock<IConfiguration>();
        _loggerMock = new Mock<ILogger<FileStorageService>>();
        
        // Настройка конфигурации для local storage
        _configurationMock.Setup(c => c["FileStorage:Provider"]).Returns("local");
        _configurationMock.Setup(c => c["FileStorage:LocalPath"]).Returns("test-uploads");
        
        _fileStorageService = new FileStorageService(
            _configurationMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task SaveFileAsync_WithValidFile_SavesSuccessfully()
    {
        // Arrange
        var fileName = "test.txt";
        var folder = "test-folder";
        var content = "Test file content";
        var fileStream = new MemoryStream(Encoding.UTF8.GetBytes(content));

        try
        {
            // Act
            var result = await _fileStorageService.SaveFileAsync(fileStream, fileName, folder);

            // Assert
            Assert.NotNull(result);
            Assert.Contains(fileName, result);
        }
        finally
        {
            // Cleanup
            fileStream.Dispose();
            if (Directory.Exists("test-uploads"))
            {
                Directory.Delete("test-uploads", true);
            }
        }
    }

    [Fact]
    public async Task GetFileAsync_WithValidPath_ReturnsStream()
    {
        // Arrange
        var fileName = "test-get.txt";
        var folder = "test-folder";
        var content = "Test content";
        var fileStream = new MemoryStream(Encoding.UTF8.GetBytes(content));

        try
        {
            // Save file first
            var savedPath = await _fileStorageService.SaveFileAsync(fileStream, fileName, folder);
            
            // Act
            var resultStream = await _fileStorageService.GetFileAsync(savedPath);
            
            // Assert
            Assert.NotNull(resultStream);
            
            using var reader = new StreamReader(resultStream);
            var resultContent = await reader.ReadToEndAsync();
            Assert.Equal(content, resultContent);
        }
        finally
        {
            fileStream.Dispose();
            if (Directory.Exists("test-uploads"))
            {
                Directory.Delete("test-uploads", true);
            }
        }
    }

    [Fact]
    public async Task DeleteFileAsync_WithValidPath_DeletesFile()
    {
        // Arrange
        var fileName = "test-delete.txt";
        var folder = "test-folder";
        var content = "Test content";
        var fileStream = new MemoryStream(Encoding.UTF8.GetBytes(content));

        try
        {
            // Save file first
            var savedPath = await _fileStorageService.SaveFileAsync(fileStream, fileName, folder);
            
            // Act
            await _fileStorageService.DeleteFileAsync(savedPath);
            
            // Assert
            Assert.False(File.Exists(savedPath));
        }
        finally
        {
            fileStream.Dispose();
            if (Directory.Exists("test-uploads"))
            {
                Directory.Delete("test-uploads", true);
            }
        }
    }
}

