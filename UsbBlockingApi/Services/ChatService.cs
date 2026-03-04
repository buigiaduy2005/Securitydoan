// ═══════════════════════════════════════════════════════════════════════════
// CHAT SERVICE - Business Logic with Insider Threat Detection
// Services/ChatService.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Driver;

using MongoDB.Bson;
using UsbBlockingApi.Models;
using BCrypt.Net;

namespace UsbBlockingApi.Services;

using System.Security.Cryptography;
using System.Text;


public class ChatService
{
    private readonly ChatDbContext _chatDb;
    private readonly ILogger<ChatService> _logger;

    public ChatService(ChatDbContext chatDb, ILogger<ChatService> logger, IConfiguration config)
    {
        _chatDb = chatDb;
        _logger = logger;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // USER MANAGEMENT
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<ChatUser> RegisterUserAsync(string username, string password, string fullName, string? linkedAgentId, string role = "Employee")
    {
        // Validate linked agent if provided
        if (!string.IsNullOrEmpty(linkedAgentId))
        {
            var agent = await _chatDb.Agents.Find(a => a.AgentId == linkedAgentId).FirstOrDefaultAsync();
            if (agent == null)
            {
                throw new Exception($"Agent '{linkedAgentId}' not found in UsbBlockingDb");
            }
            _logger.LogInformation("User '{Username}' linked to agent '{AgentId}' ({MachineName})", 
                username, linkedAgentId, agent.MachineName);
        }

        // Check if username exists
        var existing = await _chatDb.ChatUsers.Find(u => u.Username == username).FirstOrDefaultAsync();
        if (existing != null)
        {
            throw new Exception($"Username '{username}' already exists");
        }

        var user = new ChatUser
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FullName = fullName,
            LinkedAgentId = linkedAgentId,
            Role = role
        };

        await _chatDb.ChatUsers.InsertOneAsync(user);
        _logger.LogInformation("Registered new chat user: {Username} (Linked: {Agent})", username, linkedAgentId ?? "None");

        return user;
    }

    public async Task<ChatUser?> AuthenticateAsync(string username, string password)
    {
        var user = await _chatDb.ChatUsers.Find(u => u.Username == username).FirstOrDefaultAsync();
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            return null;
        }

        // Update last seen
        await _chatDb.ChatUsers.UpdateOneAsync(
            u => u.Id == user.Id,
            Builders<ChatUser>.Update.Set(u => u.LastSeen, DateTime.UtcNow));

        return user;
    }

    public async Task<List<ChatUser>> GetAllUsersAsync()
    {
        return await _chatDb.ChatUsers.Find(_ => true).ToListAsync();
    }

    public async Task<ChatUser?> GetUserByIdAsync(string userId)
    {
        if (!ObjectId.TryParse(userId, out _)) return null;
        return await _chatDb.ChatUsers.Find(u => u.Id == userId).FirstOrDefaultAsync();
    }

    
    public async Task UpdateUserAsync(string userId, string? fullName, string? role, string? linkedAgentId, string? publicKey = null)
    {
        var user = await GetUserByIdAsync(userId);
        if (user == null) throw new Exception("User not found");

        var update = Builders<ChatUser>.Update
            .Set(u => u.FullName, fullName ?? user.FullName)
            .Set(u => u.Role, role ?? user.Role)
            .Set(u => u.LinkedAgentId, linkedAgentId ?? user.LinkedAgentId); // Only update if provided
        
        if (!string.IsNullOrEmpty(publicKey))
        {
            update = update.Set(u => u.PublicKey, publicKey);
        }

        await _chatDb.ChatUsers.UpdateOneAsync(u => u.Id == userId, update);
        _logger.LogInformation("Updated user: {Username}", user.Username);
    }

    public async Task DeleteUserAsync(string userId)
    {
        var user = await GetUserByIdAsync(userId);
        if (user == null) throw new Exception("User not found");

        await _chatDb.ChatUsers.DeleteOneAsync(u => u.Id == userId);
        _logger.LogInformation("Deleted user: {Username}", user.Username);
    }

    public async Task RegisterFaceAsync(string userId, string faceDescriptorJson)
    {
        var user = await GetUserByIdAsync(userId);
        if (user == null) throw new Exception("User not found");

        var update = Builders<ChatUser>.Update.Set(u => u.FaceDescriptor, faceDescriptorJson);
        await _chatDb.ChatUsers.UpdateOneAsync(u => u.Id == userId, update);
        
        _logger.LogInformation("Registered FaceID for user: {Username}", user.Username);
    }

    public async Task<ChatUser?> AuthenticateFaceAsync(string faceDescriptorJson)
    {
        try 
        {
            var inputDescriptor = System.Text.Json.JsonSerializer.Deserialize<float[]>(faceDescriptorJson);
            if (inputDescriptor == null) return null;

            var users = await GetAllUsersAsync();

            foreach (var user in users)
            {
                if (string.IsNullOrEmpty(user.FaceDescriptor)) continue;
                
                var storedDescriptor = System.Text.Json.JsonSerializer.Deserialize<float[]>(user.FaceDescriptor);
                if (storedDescriptor == null) continue;

                var distance = CalculateEuclideanDistance(inputDescriptor, storedDescriptor);
                if (distance < 0.5) // Threshold strictness (0.5 is good)
                {
                    // Update last seen
                    await _chatDb.ChatUsers.UpdateOneAsync(
                        u => u.Id == user.Id,
                        Builders<ChatUser>.Update.Set(u => u.LastSeen, DateTime.UtcNow));
                        
                    return user;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking face match");
        }
        return null;
    }

    private double CalculateEuclideanDistance(float[] d1, float[] d2)
    {
        if (d1.Length != d2.Length) return 100;
        double sum = 0;
        for (int i = 0; i < d1.Length; i++)
        {
            sum += Math.Pow(d1[i] - d2[i], 2);
        }
        return Math.Sqrt(sum);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // CONVERSATION MANAGEMENT
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<Conversation> CreateConversationAsync(List<string> participantIds, string type = "Direct", string? name = null)
    {
        var conversation = new Conversation
        {
            Participants = participantIds,
            Type = type,
            Name = name ?? ""
        };

        await _chatDb.Conversations.InsertOneAsync(conversation);
        return conversation;
    }

    public async Task<Conversation?> GetConversationAsync(string conversationId)
    {
        return await _chatDb.Conversations.Find(c => c.Id == conversationId).FirstOrDefaultAsync();
    }

    public async Task<List<Conversation>> GetUserConversationsAsync(string userId)
    {
        return await _chatDb.Conversations
            .Find(c => c.Participants.Contains(userId))
            .SortByDescending(c => c.LastMessageAt)
            .ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MESSAGE MANAGEMENT WITH INSIDER THREAT DETECTION
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<ChatMessage> SendMessageAsync(string senderId, string conversationId, string content, string type = "Text")
    {
        // 1. Get sender info
        var sender = await GetUserByIdAsync(senderId);
        if (sender == null)
        {
            throw new Exception("Sender not found");
        }

        // 2. INSIDER THREAT CHECK: Verify sender's workstation status
        if (!string.IsNullOrEmpty(sender.LinkedAgentId))
        {
            var agent = await _chatDb.Agents.Find(a => a.AgentId == sender.LinkedAgentId).FirstOrDefaultAsync();
            
            if (agent == null)
            {
                _logger.LogWarning("INSIDER THREAT: User {Username} has invalid LinkedAgentId: {AgentId}", 
                    sender.Username, sender.LinkedAgentId);
                
                await LogAuditEventAsync("InvalidAgent", senderId, null, 
                    $"User attempted to send message with invalid LinkedAgentId: {sender.LinkedAgentId}",
                    sender.LinkedAgentId, "Unknown");
                
                throw new Exception("Invalid workstation link. Contact administrator.");
            }

            if (agent.Status != "Online")
            {
                _logger.LogWarning("INSIDER THREAT: User {Username} attempting to send from OFFLINE workstation {MachineName}", 
                    sender.Username, agent.MachineName);
                
                await LogAuditEventAsync("OfflineWorkstation", senderId, null, 
                    $"User attempted to send message from offline workstation: {agent.MachineName}",
                    sender.LinkedAgentId, agent.Status);
                
                throw new Exception($"Your workstation ({agent.MachineName}) is currently OFFLINE. Message blocked for security.");
            }

            _logger.LogInformation("✓ Insider Threat Check: User {Username} workstation {MachineName} is ONLINE", 
                sender.Username, agent.MachineName);
        }

        // 3. Verify conversation exists and user is participant
        var conversation = await GetConversationAsync(conversationId);
        if (conversation == null || !conversation.Participants.Contains(senderId))
        {
            throw new Exception("Invalid conversation or user not a participant");
        }

        // 4. Create and save message
        var message = new ChatMessage
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content, // Store as-is (Client encrypts it)
            Type = type
        };

        await _chatDb.ChatMessages.InsertOneAsync(message);

        // 5. Update conversation last message time
        await _chatDb.Conversations.UpdateOneAsync(
            c => c.Id == conversationId,
            Builders<Conversation>.Update.Set(c => c.LastMessageAt, DateTime.UtcNow));

        // 6. Log successful message
        await LogAuditEventAsync("MessageSent", senderId, null, 
            $"Message sent to conversation {conversationId}",
            sender.LinkedAgentId, "Online");

        return message;
    }

    public async Task<List<ChatMessage>> GetConversationMessagesAsync(string conversationId, int limit = 50)
    {
        return await _chatDb.ChatMessages
            .Find(m => m.ConversationId == conversationId && !m.IsDeleted)
            .SortByDescending(m => m.Timestamp)
            .Limit(limit)
            .ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // AUDIT LOGGING
    // ═══════════════════════════════════════════════════════════════════════

    public async Task LogAuditEventAsync(string eventType, string userId, string? targetUserId, 
        string? details, string? linkedAgentId = null, string? agentStatus = null)
    {
        var log = new ChatAuditLog
        {
            EventType = eventType,
            UserId = userId,
            TargetUserId = targetUserId,
            Details = details,
            LinkedAgentId = linkedAgentId,
            AgentStatus = agentStatus
        };

        await _chatDb.ChatAuditLogs.InsertOneAsync(log);
    }

    public async Task<List<ChatAuditLog>> GetAuditLogsAsync(int limit = 100)
    {
        return await _chatDb.ChatAuditLogs
            .Find(_ => true)
            .SortByDescending(l => l.Timestamp)
            .Limit(limit)
            .ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // FEED MANAGEMENT
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<FeedPost> CreatePostAsync(string authorId, string content, string? imageUrl = null)
    {
        var author = await GetUserByIdAsync(authorId);
        if (author == null) throw new Exception("Author not found");

        var post = new FeedPost
        {
            AuthorId = authorId,
            AuthorName = author.Role == "Admin" ? "Admin System" : author.FullName, // Customize logic as needed
            Content = content,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow
        };

        await _chatDb.FeedPosts.InsertOneAsync(post);
        return post;
    }

    public async Task<FeedPost> CreateSystemPostAsync(string adminId, string content, string? imageUrl = null)
    {
        var post = new FeedPost
        {
            AuthorId = adminId,
            AuthorName = "Admin System",
            AuthorAvatar = "",
            Content = content,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow
        };

        await _chatDb.FeedPosts.InsertOneAsync(post);
        return post;
    }



    public async Task<List<FeedPost>> GetPostsAsync(int limit = 50)
    {
        return await _chatDb.FeedPosts
            .Find(_ => true)
            .SortByDescending(p => p.CreatedAt)
            .Limit(limit)
            .ToListAsync();
    }

    public async Task DeletePostAsync(string postId)
    {
        if (!MongoDB.Bson.ObjectId.TryParse(postId, out _))
            throw new Exception("Invalid Post ID format");

        var result = await _chatDb.FeedPosts.DeleteOneAsync(p => p.Id == postId);
        if (result.DeletedCount == 0)
        {
            throw new Exception("Post not found");
        }
    }
}
