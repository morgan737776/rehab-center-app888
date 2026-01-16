using FluentAssertions;
using Moq;
using RehabCenter.Application.Commands;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using Xunit;

namespace RehabCenter.Application.Tests.Commands;

/// <summary>
/// Unit тесты для SendMessageCommandHandler
/// </summary>
public class SendMessageCommandHandlerTests
{
    private readonly Mock<IMessageService> _messageServiceMock;
    private readonly Mock<Microsoft.Extensions.Logging.ILogger<SendMessageCommandHandler>> _loggerMock;
    private readonly SendMessageCommandHandler _handler;

    public SendMessageCommandHandlerTests()
    {
        _messageServiceMock = new Mock<IMessageService>();
        _loggerMock = new Mock<Microsoft.Extensions.Logging.ILogger<SendMessageCommandHandler>>();
        _handler = new SendMessageCommandHandler(_messageServiceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsMessageObject()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var content = "Тестовое сообщение";
        var messageId = Guid.NewGuid();

        var command = new SendMessageCommand(
            conversationId,
            senderId,
            content,
            MessageType.Text);

        var expectedMessage = new Message
        {
            Id = messageId,
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            Type = MessageType.Text,
            CreatedAt = DateTime.UtcNow,
        };

        _messageServiceMock
            .Setup(x => x.SendMessageAsync(
                It.Is<Guid>(id => id == conversationId),
                It.Is<Guid>(id => id == senderId),
                It.Is<string>(c => c == content),
                It.Is<MessageType>(t => t == MessageType.Text),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<long?>(),
                It.IsAny<string?>(),
                It.IsAny<Guid?>()))
            .ReturnsAsync(expectedMessage);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        _messageServiceMock.Verify(x => x.SendMessageAsync(
            conversationId,
            senderId,
            content,
            MessageType.Text,
            null,
            null,
            null,
            null,
            null), Times.Once);
    }

    [Fact]
    public async Task Handle_WithFile_ReturnsMessageWithFileInfo()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var content = "Сообщение с файлом";
        var fileUrl = "https://example.com/file.pdf";
        var fileName = "document.pdf";
        var fileSize = 1024L;
        var mimeType = "application/pdf";

        var command = new SendMessageCommand(
            conversationId,
            senderId,
            content,
            MessageType.File,
            fileUrl,
            fileName,
            fileSize,
            mimeType);

        var expectedMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            Type = MessageType.File,
            FileUrl = fileUrl,
            FileName = fileName,
            FileSize = fileSize,
            MimeType = mimeType,
        };

        _messageServiceMock
            .Setup(x => x.SendMessageAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<MessageType>(),
                It.Is<string?>(url => url == fileUrl),
                It.Is<string?>(name => name == fileName),
                It.Is<long?>(size => size == fileSize),
                It.Is<string?>(mime => mime == mimeType),
                It.IsAny<Guid?>()))
            .ReturnsAsync(expectedMessage);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        _messageServiceMock.Verify(x => x.SendMessageAsync(
            conversationId,
            senderId,
            content,
            MessageType.File,
            fileUrl,
            fileName,
            fileSize,
            mimeType,
            null), Times.Once);
    }

    [Fact]
    public async Task Handle_WithReply_ReturnsMessageWithReplyTo()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var replyToMessageId = Guid.NewGuid();
        var content = "Ответ на сообщение";

        var command = new SendMessageCommand(
            conversationId,
            senderId,
            content,
            MessageType.Text,
            replyToMessageId: replyToMessageId);

        var expectedMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            Type = MessageType.Text,
            ReplyToMessageId = replyToMessageId,
        };

        _messageServiceMock
            .Setup(x => x.SendMessageAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<MessageType>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<long?>(),
                It.IsAny<string?>(),
                It.Is<Guid?>(id => id == replyToMessageId)))
            .ReturnsAsync(expectedMessage);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        _messageServiceMock.Verify(x => x.SendMessageAsync(
            conversationId,
            senderId,
            content,
            MessageType.Text,
            null,
            null,
            null,
            null,
            replyToMessageId), Times.Once);
    }
}


