using MediatR;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Commands;

/// <summary>
/// CQRS Command: Отправить сообщение
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class SendMessageCommand : IRequest<object>
{
    public Guid ConversationId { get; }
    public Guid SenderId { get; }
    public string Content { get; }
    public MessageType Type { get; }
    public string? FileUrl { get; }
    public string? FileName { get; }
    public long? FileSize { get; }
    public string? MimeType { get; }
    public Guid? ReplyToMessageId { get; }

    public SendMessageCommand(
        Guid conversationId,
        Guid senderId,
        string content,
        MessageType type = MessageType.Text,
        string? fileUrl = null,
        string? fileName = null,
        long? fileSize = null,
        string? mimeType = null,
        Guid? replyToMessageId = null)
    {
        ConversationId = conversationId;
        SenderId = senderId;
        Content = content;
        Type = type;
        FileUrl = fileUrl;
        FileName = fileName;
        FileSize = fileSize;
        MimeType = mimeType;
        ReplyToMessageId = replyToMessageId;
    }
}

/// <summary>
/// CQRS Command Handler: Обработчик команды отправки сообщения
/// </summary>
public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, object>
{
    private readonly IMessageService _messageService;
    private readonly ILogger<SendMessageCommandHandler> _logger;

    public SendMessageCommandHandler(
        IMessageService messageService,
        ILogger<SendMessageCommandHandler> logger)
    {
        _messageService = messageService;
        _logger = logger;
    }

    public async Task<object> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await _messageService.SendMessageAsync(
            request.ConversationId,
            request.SenderId,
            request.Content,
            request.Type,
            request.FileUrl,
            request.FileName,
            request.FileSize,
            request.MimeType,
            request.ReplyToMessageId);

        _logger.LogInformation("Message sent: {MessageId} in conversation {ConversationId}", 
            message.Id, request.ConversationId);

        return new
        {
            message.Id,
            message.ConversationId,
            message.SenderId,
            message.Content,
            message.Type,
            message.FileUrl,
            message.FileName,
            message.CreatedAt
        };
    }
}

