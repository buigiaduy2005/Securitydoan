using Microsoft.AspNetCore.SignalR;

namespace UsbBlockingApi.Hubs;

/// <summary>
/// SignalR Hub cho real-time notifications giữa Server, Admin Dashboard và Agent
/// </summary>
public class UsbNotificationHub : Hub
{
    private readonly ILogger<UsbNotificationHub> _logger;

    public UsbNotificationHub(ILogger<UsbNotificationHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Agent gọi khi connect để join group theo machine name
    /// </summary>
    public async Task JoinAgentGroup(string machineName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"agent_{machineName}");
        _logger.LogInformation("Agent {MachineName} joined group", machineName);
    }

    /// <summary>
    /// Admin gọi khi connect để join admin group
    /// </summary>
    public async Task JoinAdminGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        _logger.LogInformation("Admin {ConnectionId} joined admin group", Context.ConnectionId);
    }

    /// <summary>
    /// Notify tất cả admin về USB request mới
    /// </summary>
    public async Task NotifyAdmins(object request)
    {
        await Clients.Group("admins").SendAsync("OnUsbRequestReceived", request);
    }

    /// <summary>
    /// Gửi lệnh UNLOCK/KEEP_BLOCK về agent cụ thể
    /// </summary>
    public async Task SendCommandToAgent(string machineName, string command, string requestId)
    {
        await Clients.Group($"agent_{machineName}").SendAsync("OnCommandReceived", new
        {
            Command = command,
            RequestId = requestId
        });
        _logger.LogInformation("Sent command {Command} to agent {MachineName}", command, machineName);
    }

    // Map UserId <-> ConnectionId
    private static readonly Dictionary<string, string> UserConnections = new();
    private static readonly object ConnectionLock = new();

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            lock (ConnectionLock)
            {
                UserConnections[userId] = Context.ConnectionId;
            }
            _logger.LogInformation("User {UserId} connected with ID {ConnectionId}", userId, Context.ConnectionId);
        }
        
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
         if (!string.IsNullOrEmpty(userId))
        {
            lock (ConnectionLock)
            {
                if (UserConnections.ContainsKey(userId))
                {
                    UserConnections.Remove(userId);
                }
            }
        }
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    // ==========================================
    // Signaling Methods (WebRTC)
    // ==========================================

    public async Task CallUser(string targetUserId, object offer, string callerName)
    {
        var callerId = Context.UserIdentifier;
        string? targetConnectionId = null;

        lock (ConnectionLock)
        {
            UserConnections.TryGetValue(targetUserId, out targetConnectionId);
        }

        if (targetConnectionId != null)
        {
            await Clients.Client(targetConnectionId).SendAsync("OnCallReceived", new
            {
                CallerId = callerId,
                CallerName = callerName,
                Offer = offer
            });
            _logger.LogInformation("Call initiated from {Caller} to {Target}", callerId, targetUserId);
        }
        else
        {
            // Notify caller that user is offline
            await Clients.Caller.SendAsync("OnUserOffline", targetUserId);
        }
    }

    public async Task AnswerCall(string targetUserId, object answer)
    {
        string? targetConnectionId = null;
        lock (ConnectionLock)
        {
            UserConnections.TryGetValue(targetUserId, out targetConnectionId);
        }

        if (targetConnectionId != null)
        {
            await Clients.Client(targetConnectionId).SendAsync("OnCallAnswered", new
            {
                Answer = answer,
                ResponderId = Context.UserIdentifier
            });
             _logger.LogInformation("Call answered by {Responder} to {Target}", Context.UserIdentifier, targetUserId);
        }
    }

    public async Task SendIceCandidate(string targetUserId, object candidate)
    {
        string? targetConnectionId = null;
        lock (ConnectionLock)
        {
            UserConnections.TryGetValue(targetUserId, out targetConnectionId);
        }

        if (targetConnectionId != null)
        {
            await Clients.Client(targetConnectionId).SendAsync("OnIceCandidateReceived", new
            {
                Candidate = candidate,
                SenderId = Context.UserIdentifier
            });
        }
    }
    
    public async Task RejectCall(string targetUserId)
    {
        string? targetConnectionId = null;
        lock (ConnectionLock)
        {
             UserConnections.TryGetValue(targetUserId, out targetConnectionId);
        }

        if (targetConnectionId != null)
        {
            await Clients.Client(targetConnectionId).SendAsync("OnCallRejected", new 
            {
                RejectorId = Context.UserIdentifier
            });
        }
    }
}
