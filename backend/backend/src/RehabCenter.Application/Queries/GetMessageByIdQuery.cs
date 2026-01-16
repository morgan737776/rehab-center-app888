using MediatR;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Queries;

/// <summary>
/// CQRS Query: Получить сообщение по ID
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class GetMessageByIdQuery : IRequest<object?>
{
    public Guid MessageId { get; }

    public GetMessageByIdQuery(Guid messageId)
    {
        MessageId = messageId;
    }
}

/// <summary>
/// CQRS Query Handler: Обработчик запроса получения сообщения
/// </summary>
public class GetMessageByIdQueryHandler : IRequestHandler<GetMessageByIdQuery, object?>
{
    private readonly RehabCenterDbContext _context;

    public GetMessageByIdQueryHandler(RehabCenterDbContext context)
    {
        _context = context;
    }

    public async Task<object?> Handle(GetMessageByIdQuery request, CancellationToken cancellationToken)
    {
        var message = await _context.Messages
            .AsNoTracking()
            .Where(m => m.Id == request.MessageId && !m.IsDeleted)
            .Select(m => new
            {
                m.Id,
                m.ConversationId,
                m.SenderId,
                SenderName = $"{m.Sender.FirstName} {m.Sender.LastName}",
                m.Content,
                m.Type,
                m.FileUrl,
                m.FileName,
                m.FileSize,
                m.MimeType,
                m.ReplyToMessageId,
                m.CreatedAt,
                m.UpdatedAt,
                ReadCount = _context.MessageReads.Count(r => r.MessageId == m.Id && !r.IsDeleted)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return message;
    }
}

