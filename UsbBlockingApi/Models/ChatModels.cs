// ═══════════════════════════════════════════════════════════════════════════
// CHAT MODELS - Models for InsiderChat System
// Models/ChatModels.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace UsbBlockingApi.Models;

/// <summary>
/// Chat User - Linked to physical workstation (Agent)
/// </summary>
public class ChatUser
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("username")]
    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("fullName")]
    [JsonPropertyName("fullName")]
    public string FullName { get; set; } = string.Empty;

    [BsonElement("role")]
    [JsonPropertyName("role")]
    public string Role { get; set; } = "Employee"; // Employee, Manager, Admin
    
    /// <summary>
    /// Links this user to their physical workstation in UsbBlockingDb
    /// Example: "agent-new-01" from UsbBlockingDb.agents collection
    /// </summary>
    [BsonElement("linkedAgentId")]
    [JsonPropertyName("linkedAgentId")]
    public string? LinkedAgentId { get; set; }
    
    /// <summary>
    /// Public key for end-to-end encryption (optional)
    /// </summary>
    [BsonElement("publicKey")]
    [JsonPropertyName("publicKey")]
    public string? PublicKey { get; set; }
    
    [BsonElement("isOnline")]
    [JsonPropertyName("isOnline")]
    public bool IsOnline { get; set; } = false;

    [BsonElement("lastSeen")]
    [JsonPropertyName("lastSeen")]
    public DateTime? LastSeen { get; set; }

    [BsonElement("createdAt")]
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Face ID Descriptor (JSON string of float[])
    /// </summary>
    [BsonElement("faceDescriptor")]
    [JsonPropertyName("faceDescriptor")]
    public string? FaceDescriptor { get; set; }
}

/// <summary>
/// Chat Message
/// </summary>
public class ChatMessage
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string ConversationId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string SenderId { get; set; } = string.Empty;

    /// <summary>
    /// Message content (should be encrypted)
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Message type: Text, File, Image, System
    /// </summary>
    public string Type { get; set; } = "Text";

    /// <summary>
    /// File URL if type is File/Image
    /// </summary>
    public string? FileUrl { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}

/// <summary>
/// Conversation (1-on-1 or Group)
/// </summary>
public class Conversation
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Name { get; set; } = string.Empty; // For group chats
    public string Type { get; set; } = "Direct"; // Direct, Group
    
    /// <summary>
    /// List of user IDs participating in this conversation
    /// </summary>
    public List<string> Participants { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Audit Log for chat activities
/// </summary>
public class ChatAuditLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string EventType { get; set; } = string.Empty; // Login, SendMessage, Blocked, etc.
    public string UserId { get; set; } = string.Empty;
    public string? TargetUserId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// For Insider Threat tracking
    /// </summary>
    public string? LinkedAgentId { get; set; }
    public string? AgentStatus { get; set; } // Online/Offline at the time
}

/// <summary>
/// Admin Feed Post
/// </summary>
public class FeedPost
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Content { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    
    public string AuthorId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = "Admin";
    public string? AuthorAvatar { get; set; } // Optional: URL or Icon name

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int Likes { get; set; } = 0;
    public int Comments { get; set; } = 0;
}
