using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Queries;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.Application.Tests.Queries;

/// <summary>
/// Unit тесты для GetMessageByIdQueryHandler
/// </summary>
public class GetMessageByIdQueryHandlerTests
{
    private readonly DbContextOptions<RehabCenterDbContext> _options;

    public GetMessageByIdQueryHandlerTests()
    {
        _options = new DbContextOptionsBuilder<RehabCenterDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
    }

    [Fact]
    public async Task Handle_ValidId_ReturnsMessageObject()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetMessageByIdQueryHandler(context);

        var user = new Core.Entities.ApplicationUser
        {
            UserName = "testuser",
            Email = "test@example.com",
            FirstName = "Иван",
            LastName = "Иванов",
        };
        context.Users.Add(user);

        var conversation = new Conversation
        {
            CreatedById = user.Id,
            Type = ConversationType.Private,
            CreatedAt = DateTime.UtcNow,
        };
        context.Conversations.Add(conversation);

        var message = new Message
        {
            ConversationId = conversation.Id,
            SenderId = user.Id,
            Content = "Тестовое сообщение",
            Type = MessageType.Text,
            CreatedAt = DateTime.UtcNow,
        };
        context.Messages.Add(message);
        await context.SaveChangesAsync();

        var query = new GetMessageByIdQuery(message.Id);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        dynamic messageObj = result!;
        Assert.Equal(message.Id, (Guid)messageObj.Id);
        Assert.Equal(conversation.Id, (Guid)messageObj.ConversationId);
        Assert.Equal(message.Content, messageObj.Content.ToString());
    }

    [Fact]
    public async Task Handle_InvalidId_ReturnsNull()
    {
        // Arrange
        using var context = new RehabCenterDbContext(_options);
        var handler = new GetMessageByIdQueryHandler(context);

        var query = new GetMessageByIdQuery(Guid.NewGuid());

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }
}


