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
        
        // Also join group by UserIdentifier (if different or if username is display name)
        if (!string.IsNullOrEmpty(Context.UserIdentifier) && Context.UserIdentifier != username)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, Context.UserIdentifier);
        }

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
    /// Join a video conferencing room
    /// </summary>
    public async Task JoinVideoRoom(string roomCode)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"video_{roomCode}");
        // Notify others
        var username = Context.User?.Identity?.Name ?? "Unknown";
        await Clients.OthersInGroup($"video_{roomCode}").SendAsync("UserJoinedVideo", username, Context.UserIdentifier);
        _logger.LogInformation("User {User} joined video room {Code}", username, roomCode);
    }

    public async Task LeaveVideoRoom(string roomCode)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"video_{roomCode}");
        var username = Context.User?.Identity?.Name ?? "Unknown";
        await Clients.OthersInGroup($"video_{roomCode}").SendAsync("UserLeftVideo", username, Context.UserIdentifier);
    }

    /// <summary>
    /// Generic WebRTC Signaling for Mesh Network
    /// </summary>
    public async Task SignalWebRTC(string targetUserId, object signalData)
    {
        // Direct message to target user
        // We know users are joined to their own userId group in OnConnectedAsync
        // (Correction: ChatHub joins 'username', but we need to ensure unique ID targeting)
        
        // Actually, in OnConnectedAsync we did `await Groups.AddToGroupAsync(Context.ConnectionId, username);`
        // But `targetUserId` might be the DB ID, not username.
        // Let's assume targetUserId is the ID.
        // We need to map UserId -> ConnectionId or just rely on a group named by UserId.
        
        // Let's verify how OnConnectedAsync adds groups
        // Line 32: await Groups.AddToGroupAsync(Context.ConnectionId, username); 
        // We really should use UserId for uniqueness.
        // Let's assume the client sends the correct "signalTarget" (which is likely the username based on current ChatHub logic).
        
        // However, for robustness, I'll assume target is the Username for now, 
        // OR I will update OnConnected to also join a group named by UserId.
        
        // Re-reading OnConnected:
        // var username = Context.User?.Identity?.Name ?? "Unknown"; (This is actually UserId based on GenerateJwtToken ClaimTypes.NameIdentifier ? No, let's check GenerateJwtToken)
        
        // In ChatController.GenerateJwtToken:
        // new Claim(ClaimTypes.NameIdentifier, userId),
        // new Claim(ClaimTypes.Name, userId), (Wait, Name is also UserId?)
        
        // If Name is UserId, then `Context.User?.Identity?.Name` is UserId.
        // So `Groups.AddToGroupAsync(Context.ConnectionId, username)` is actually adding to a group named by UserId.
        // So we can target `targetUserId` directly.
        
        // Use UserIdentifier (GUID) as senderId for consistent peer lookup
        var senderId = Context.UserIdentifier ?? Context.User?.Identity?.Name;
        await Clients.Group(targetUserId).SendAsync("ReceiveSignalWebRTC", senderId, signalData);
    }

    /// <summary>
    /// User Typing Indicator
    /// </summary>
    public async Task UserTyping(string conversationId, bool isTyping)
    {
        var username = Context.User?.Identity?.Name ?? "Unknown";
        await Clients.OthersInGroup($"conversation_{conversationId}").SendAsync("UserTyping", username, isTyping);
    }
}
