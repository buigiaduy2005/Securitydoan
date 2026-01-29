// ═══════════════════════════════════════════════════════════════════════════
// CHAT HUB - Real-time messaging with SignalR
// Hubs/ChatHub.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using UsbBlockingApi.Services;
using UsbBlockingApi.Models;

namespace UsbBlockingApi.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ChatService _chatService;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(ChatService chatService, ILogger<ChatHub> logger)
    {
        _chatService = chatService;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var username = Context.User?.Identity?.Name ?? "Unknown";
        _logger.LogInformation("User {Username} connected to Chat Hub. ConnectionId: {ConnectionId}", 
            username, Context.ConnectionId);

        // Join personal room (for direct messages)
        await Groups.AddToGroupAsync(Context.ConnectionId, username);

        // Notify others that user is online
        await Clients.Others.SendAsync("UserOnline", username);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var username = Context.User?.Identity?.Name ?? "Unknown";
        _logger.LogInformation("User {Username} disconnected from Chat Hub", username);

        // Notify others that user is offline
        await Clients.Others.SendAsync("UserOffline", username);

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Join a conversation group
    /// </summary>
    public async Task JoinConversation(string conversationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
        _logger.LogDebug("User joined conversation {ConversationId}", conversationId);
    }

    /// <summary>
    /// Leave a conversation group
    /// </summary>
    public async Task LeaveConversation(string conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
        _logger.LogDebug("User left conversation {ConversationId}", conversationId);
    }

    /// <summary>
    /// Send a message (with Insider Threat check in ChatService)
    /// </summary>
    public async Task SendMessage(string conversationId, string content)
    {
        try
        {
            var username = Context.User?.Identity?.Name ?? throw new Exception("User not authenticated");

            // Get sender by username
            var users = await _chatService.GetAllUsersAsync();
            var sender = users.FirstOrDefault(u => u.Username == username);
            if (sender == null)
            {
                throw new Exception("Sender not found");
            }

            // ChatService will perform Insider Threat check
            var message = await _chatService.SendMessageAsync(sender.Id!, conversationId, content);

            // Broadcast to all participants in the conversation
            await Clients.Group($"conversation_{conversationId}").SendAsync("ReceiveMessage", new
            {
                MessageId = message.Id,
                ConversationId = message.ConversationId,
                SenderId = message.SenderId,
                SenderName = sender.FullName,
                Content = message.Content,
                Timestamp = message.Timestamp
            });

            _logger.LogInformation("Message sent by {Username} to conversation {ConversationId}", 
                username, conversationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message");
            
            // Send error back to sender only
            await Clients.Caller.SendAsync("MessageError", new
            {
                Error = ex.Message,
                Timestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Typing indicator
    /// </summary>
    public async Task UserTyping(string conversationId, bool isTyping)
    {
        var username = Context.User?.Identity?.Name ?? "Unknown";
        await Clients.OthersInGroup($"conversation_{conversationId}").SendAsync("UserTyping", username, isTyping);
    }
}
