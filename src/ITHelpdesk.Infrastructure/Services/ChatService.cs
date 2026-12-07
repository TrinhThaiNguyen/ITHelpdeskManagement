using ITHelpdesk.Application.Common.Interfaces;
using ITHelpdesk.Application.DTOs.Chat;
using ITHelpdesk.Application.DTOs.Pagination;
using ITHelpdesk.Application.Interfaces.Repositories;
using ITHelpdesk.Application.Interfaces.Services;
using ITHelpdesk.Domain.Entities.Chat;
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITHelpdesk.Infrastructure.Services;

public class ChatService : IChatService
{
    private readonly AppDbContext _context;
    private readonly IChatRepository _chatRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IChatMessagePublisher _chatMessagePublisher;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        AppDbContext context,
        IChatRepository chatRepository,
        IUnitOfWork unitOfWork,
        IChatMessagePublisher chatMessagePublisher,
        ILogger<ChatService> logger)
    {
        _context = context;
        _chatRepository = chatRepository;
        _unitOfWork = unitOfWork;
        _chatMessagePublisher = chatMessagePublisher;
        _logger = logger;
    }

    private async Task<(string Name, string? Email)> GetUserSummaryAsync(
    Guid userId,
    CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Email,
                u.UserName,
                EmployeeName = _context.Employees
                    .Where(e => e.Id == u.EmployeeId)
                    .Select(e => e.FullName)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
            throw new KeyNotFoundException("User not found.");

        var name = !string.IsNullOrWhiteSpace(user.EmployeeName)
            ? user.EmployeeName
            : !string.IsNullOrWhiteSpace(user.UserName)
                ? user.UserName
                : user.Email ?? "Unknown user";

        return (name, user.Email);
    }

    private async Task<ConversationResponse> MapConversationResponseAsync(
        Conversation conversation,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var otherUserId = conversation.User1Id == currentUserId
            ? conversation.User2Id
            : conversation.User1Id;

        var otherUser = await GetUserSummaryAsync(
            otherUserId,
            cancellationToken);

        var participant = conversation.Participants
            .FirstOrDefault(p => p.UserId == currentUserId);

        if (participant == null)
        {
            throw new InvalidOperationException(
                "Conversation participant was not found.");
        }

        var lastMessage = await _context.ChatMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversation.Id)
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.Id)
            .Select(m => new
            {
                m.Content,
                m.IsDeleted
            })
            .FirstOrDefaultAsync(cancellationToken);

        var unreadCount = await _context.ChatMessages
            .CountAsync(
                m => m.ConversationId == conversation.Id &&
                     m.SenderId != currentUserId &&
                     !m.IsDeleted &&
                     (!participant.LastReadAt.HasValue ||
                      m.SentAt > participant.LastReadAt.Value),
                cancellationToken);

        return new ConversationResponse
        {
            Id = conversation.Id,
            OtherUserId = otherUserId,
            OtherUserName = otherUser.Name,
            OtherUserEmail = otherUser.Email,
            LastMessage = lastMessage == null
                ? null
                : lastMessage.IsDeleted
                    ? "Tin nhắn đã bị thu hồi"
                    : lastMessage.Content,
            LastMessageAt = conversation.LastMessageAt,
            UnreadCount = unreadCount
        };
    }

    public async Task<ConversationResponse> GetOrCreateConversationAsync(
    Guid currentUserId,
    Guid recipientId,
    CancellationToken cancellationToken = default)
{
    if (currentUserId == recipientId)
    {
        throw new ArgumentException(
            "You cannot create a conversation with yourself.");
    }

    // Validate recipient account.
    await GetUserSummaryAsync(recipientId, cancellationToken);

    // Normalize user IDs to prevent duplicate conversations.
    var user1Id = currentUserId.CompareTo(recipientId) < 0
        ? currentUserId
        : recipientId;

    var user2Id = currentUserId.CompareTo(recipientId) < 0
        ? recipientId
        : currentUserId;

    // Return existing conversation if found.
    var existingConversation =
        await _chatRepository.GetConversationBetweenUsersAsync(
            user1Id,
            user2Id,
            cancellationToken);

    if (existingConversation != null)
    {
        return await MapConversationResponseAsync(
            existingConversation,
            currentUserId,
            cancellationToken);
    }

    var conversation = new Conversation
    {
        User1Id = user1Id,
        User2Id = user2Id
    };

    var participant1 = new ConversationParticipant
    {
        ConversationId = conversation.Id,
        UserId = user1Id
    };

    var participant2 = new ConversationParticipant
    {
        ConversationId = conversation.Id,
        UserId = user2Id
    };

    try
    {
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await _chatRepository.AddConversationAsync(
                    conversation, ct);

                await _chatRepository.AddParticipantAsync(
                    participant1, ct);

                await _chatRepository.AddParticipantAsync(
                    participant2, ct);

                await _chatRepository.SaveChangesAsync(ct);
            },
            cancellationToken);
    }
    catch (DbUpdateException)
    {
        // Detach failed entities before querying again.
        _context.Entry(participant1).State = EntityState.Detached;
        _context.Entry(participant2).State = EntityState.Detached;
        _context.Entry(conversation).State = EntityState.Detached;

        // Another request may have created the same conversation.
        var concurrentConversation =
            await _chatRepository.GetConversationBetweenUsersAsync(
                user1Id,
                user2Id,
                cancellationToken);

        if (concurrentConversation == null)
            throw;

        return await MapConversationResponseAsync(
            concurrentConversation,
            currentUserId,
            cancellationToken);
    }

    // Reload conversation with participants.
    var createdConversation =
        await _chatRepository.GetConversationBetweenUsersAsync(
            user1Id,
            user2Id,
            cancellationToken);

    if (createdConversation == null)
    {
        throw new InvalidOperationException(
            "Conversation was created but could not be retrieved.");
    }

    return await MapConversationResponseAsync(
        createdConversation,
        currentUserId,
        cancellationToken);
}

    public async Task<PagedResponse<ConversationResponse>> GetConversationsAsync(
    Guid currentUserId,
    ConversationQueryParameters parameters,
    CancellationToken cancellationToken = default)
    {
        if (parameters.PageNumber < 1 ||
            parameters.PageSize < 1 ||
            parameters.PageSize > 100)
        {
            throw new ArgumentException("Invalid pagination parameters.");
        }

        var conversations = await _chatRepository.GetUserConversationsAsync(
            currentUserId,
            parameters.PageNumber,
            parameters.PageSize,
            cancellationToken);

        var totalCount = await _chatRepository.CountUserConversationsAsync(
            currentUserId,
            cancellationToken);

        var items = new List<ConversationResponse>();

        foreach (var conversation in conversations)
        {
            var response = await MapConversationResponseAsync(
                conversation,
                currentUserId,
                cancellationToken);

            items.Add(response);
        }

        return new PagedResponse<ConversationResponse>
        {
            Items = items,
            PageNumber = parameters.PageNumber,
            PageSize = parameters.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PagedResponse<ChatMessageResponse>> GetMessagesAsync(
    Guid currentUserId,
    Guid conversationId,
    int pageNumber,
    int pageSize,
    CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentException("Invalid pagination parameters.");
        }

        var conversation = await _chatRepository.GetConversationForUserAsync(
            conversationId,
            currentUserId,
            cancellationToken);

        if (conversation == null)
        {
            throw new KeyNotFoundException(
                "Conversation was not found.");
        }

        var messages = await _chatRepository.GetMessagesAsync(
            conversationId,
            pageNumber,
            pageSize,
            cancellationToken);

        // Only load delivery/read receipts for messages sent by current user.
        var myMessageIds = messages
            .Where(m => m.SenderId == currentUserId)
            .Select(m => m.Id)
            .ToList();

        var recipientUserId = conversation.User1Id == currentUserId
            ? conversation.User2Id
            : conversation.User1Id;

        var receiptByMessageId = myMessageIds.Count == 0
            ? new Dictionary<Guid, ChatMessageReceipt>()
            : await _context.ChatMessageReceipts
                .AsNoTracking()
                .Where(r =>
                    myMessageIds.Contains(r.MessageId) &&
                    r.UserId == recipientUserId)
                .ToDictionaryAsync(
                    r => r.MessageId,
                    cancellationToken);

        var totalCount = await _chatRepository.CountMessagesAsync(
            conversationId,
            cancellationToken);

        var senderIds = messages
            .Select(m => m.SenderId)
            .Distinct()
            .ToList();

        var senderNames = await (
            from user in _context.Users.AsNoTracking()
            join employee in _context.Employees.AsNoTracking()
                on user.EmployeeId equals employee.Id into employeeGroup
            from employee in employeeGroup.DefaultIfEmpty()
            where senderIds.Contains(user.Id)
            select new
            {
                user.Id,
                Name = employee != null
                    ? employee.FullName
                    : user.UserName ?? user.Email ?? "Unknown"
            })
            .ToDictionaryAsync(
                x => x.Id,
                x => x.Name,
                cancellationToken);

        var items = messages
            .OrderBy(m => m.SentAt)
            .ThenBy(m => m.Id)
            .Select(m => new ChatMessageResponse
            {
                Id = m.Id,
                ConversationId = m.ConversationId,
                SenderId = m.SenderId,
                SenderName = senderNames.GetValueOrDefault(
                    m.SenderId,
                    "Unknown"),
                Content = m.IsDeleted ? string.Empty : m.Content,
                SentAt = m.SentAt,
                DeliveredAt = receiptByMessageId
                    .GetValueOrDefault(m.Id)?.DeliveredAt,

                ReadAt = receiptByMessageId
                    .GetValueOrDefault(m.Id)?.ReadAt,
                EditedAt = m.EditedAt,
                IsDeleted = m.IsDeleted
            })
            .ToList();

        return new PagedResponse<ChatMessageResponse>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,

        };


    }

    public async Task MarkAsReadAsync(
     Guid currentUserId,
     Guid conversationId,
     CancellationToken cancellationToken = default)
    {
        var conversation =
            await _chatRepository.GetConversationForUserAsync(
                conversationId,
                currentUserId,
                cancellationToken);

        if (conversation == null)
        {
            throw new KeyNotFoundException(
                "Conversation was not found.");
        }

        var participant =
            await _chatRepository.GetParticipantForUpdateAsync(
                conversationId,
                currentUserId,
                cancellationToken);

        if (participant == null)
        {
            throw new InvalidOperationException(
                "Conversation participant was not found.");
        }

        // Load unread messages sent by the other participant.
        var unreadReceipts = await _context.ChatMessageReceipts
            .Include(r => r.Message)
            .Where(r =>
                r.UserId == currentUserId &&
                r.Message.ConversationId == conversationId &&
                r.Message.SenderId != currentUserId &&
                r.ReadAt == null)
            .ToListAsync(cancellationToken);

        var readAt = DateTime.UtcNow;

        // Update per-message read receipts.
        foreach (var receipt in unreadReceipts)
        {
            receipt.ReadAt = readAt;
        }

        // Update conversation-level read timestamp.
        participant.LastReadAt = readAt;

        // Save participant and receipts together.
        await _chatRepository.UpdateParticipantAsync(
            participant,
            cancellationToken);

        // Notify each sender after the changes are persisted.
        foreach (var receipt in unreadReceipts)
        {
            try
            {
                await _chatMessagePublisher.PublishMessageSeenAsync(
                    receipt.Message.SenderId,
                    conversationId,
                    receipt.MessageId,
                    readAt,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to publish read receipt for message {MessageId}.",
                    receipt.MessageId);
            }
        }
    }

    public async Task MarkAsDeliveredAsync(
        Guid currentUserId,
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var receipt = await _context.ChatMessageReceipts
            .Include(x => x.Message)
            .FirstOrDefaultAsync(
                x => x.MessageId == messageId
                    && x.UserId == currentUserId,
                cancellationToken);

        if (receipt == null)
        {
            throw new KeyNotFoundException(
                "Message receipt was not found.");
        }

        // Do not overwrite an existing delivery timestamp.
        if (receipt.DeliveredAt.HasValue)
        {
            return;
        }

        receipt.DeliveredAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        // Notify the sender after the receipt is saved.
        try
        {
            await _chatMessagePublisher.PublishMessageDeliveredAsync(
                receipt.Message.SenderId,
                receipt.Message.ConversationId,
                receipt.MessageId,
                receipt.DeliveredAt.Value,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish delivery receipt for message {MessageId}.",
                receipt.MessageId);
        }
    }

    public async Task<ChatMessageResponse> SendMessageAsync(
        Guid currentUserId,
        Guid conversationId,
        CreateMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var content = request.Content?.Trim();

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Message content cannot be empty.");
        }

        if (content.Length > 4000)
        {
            throw new ArgumentException(
                "Message content cannot exceed 4000 characters.");
        }

        var conversation =
            await _chatRepository.GetConversationForUserForUpdateAsync(
                conversationId,
                currentUserId,
                cancellationToken);

        if (conversation == null)
        {
            throw new KeyNotFoundException(
                "Conversation was not found.");
        }

        var message = new ChatMessage
        {
            ConversationId = conversationId,
            SenderId = currentUserId,
            Content = content,
            SentAt = DateTime.UtcNow
        };

        var recipientUserId = conversation.User1Id == currentUserId
            ? conversation.User2Id
            : conversation.User1Id;

        var receipt = new ChatMessageReceipt
        {
            MessageId = message.Id,
            UserId = recipientUserId
        };

        conversation.LastMessageAt = message.SentAt;

        // Save message and update conversation in one transaction.
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await _chatRepository.AddMessageAsync(message, ct);

                _context.ChatMessageReceipts.Add(receipt);

                await _chatRepository.SaveChangesAsync(ct);
            },
            cancellationToken);

        var sender = await GetUserSummaryAsync(
            currentUserId,
            cancellationToken);

        var response = new ChatMessageResponse
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderId,
            SenderName = sender.Name,
            Content = message.Content,
            SentAt = message.SentAt,
            EditedAt = message.EditedAt,
            IsDeleted = message.IsDeleted
        };

        // Publish only after the database transaction succeeds.
        try
        {
            await _chatMessagePublisher.PublishMessageAsync(
                response,
                recipientUserId,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // The message is already saved. Do not report it as unsaved
            // just because SignalR publishing failed.
            _logger.LogWarning(
                ex,
                "Failed to publish chat message {MessageId} for conversation {ConversationId}.",
                response.Id,
                response.ConversationId);
        }
        return response;
    }


    public async Task<ChatMessageResponse> UpdateMessageAsync(
        Guid currentUserId,
        Guid messageId,
        CreateMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var content = request.Content?.Trim();

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException(
                "Message content cannot be empty.");
        }

        if (content.Length > 4000)
        {
            throw new ArgumentException(
                "Message content cannot exceed 4000 characters.");
        }

        var message = await _chatRepository.GetMessageForUpdateAsync(
            messageId,
            cancellationToken);

        if (message == null)
        {
            throw new KeyNotFoundException("Message not found.");
        }

        if (message.SenderId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You can only edit your own messages.");
        }

        if (message.IsDeleted)
        {
            throw new ArgumentException(
                "Deleted messages cannot be edited.");
        }

        var conversation =
            await _chatRepository.GetConversationForUserForUpdateAsync(
                message.ConversationId,
                currentUserId,
                cancellationToken);

        if (conversation == null)
        {
            throw new KeyNotFoundException("Conversation not found.");
        }

        message.Content = content;
        message.EditedAt = DateTime.UtcNow;

        await _chatRepository.SaveChangesAsync(cancellationToken);

        var sender = await GetUserSummaryAsync(
            currentUserId,
            cancellationToken);

        var response = new ChatMessageResponse
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderId,
            SenderName = sender.Name,
            Content = message.Content,
            SentAt = message.SentAt,
            EditedAt = message.EditedAt,
            IsDeleted = false
        };

        try
        {
            await _chatMessagePublisher.PublishMessageUpdatedAsync(
                response,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish updated chat message {MessageId}",
                message.Id);
        }

        return response;
    }

    public async Task DeleteMessageAsync(
        Guid currentUserId,
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var message = await _chatRepository.GetMessageForUpdateAsync(
            messageId,
            cancellationToken);

        if (message == null)
        {
            throw new KeyNotFoundException("Message not found.");
        }

        if (message.SenderId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You can only delete your own messages.");
        }

        if (message.IsDeleted)
        {
            throw new ArgumentException(
                "Message has already been deleted.");
        }

        var conversation =
            await _chatRepository.GetConversationForUserForUpdateAsync(
                message.ConversationId,
                currentUserId,
                cancellationToken);

        if (conversation == null)
        {
            throw new KeyNotFoundException("Conversation not found.");
        }

        message.IsDeleted = true;
        message.Content = string.Empty;

        await _chatRepository.SaveChangesAsync(cancellationToken);

        try
        {
            await _chatMessagePublisher.PublishMessageDeletedAsync(
                message.ConversationId,
                message.Id,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish deleted chat message {MessageId}",
                message.Id);
        }
    }
}