using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UsbBlockingApi.Models;

public enum RequestStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

/// <summary>
/// USB Request - Yêu cầu khi phát hiện USB được cắm vào
/// </summary>
public class UsbRequest
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("deviceId")]
    public string DeviceId { get; set; } = string.Empty;

    [BsonElement("serialNumber")]
    public string SerialNumber { get; set; } = string.Empty;

    [BsonElement("deviceName")]
    public string DeviceName { get; set; } = string.Empty;

    [BsonElement("vendorId")]
    public string? VendorId { get; set; }

    [BsonElement("productId")]
    public string? ProductId { get; set; }

    [BsonElement("userId")]
    public string UserId { get; set; } = string.Empty;

    [BsonElement("machineName")]
    public string MachineName { get; set; } = string.Empty;

    [BsonElement("ipAddress")]
    public string? IpAddress { get; set; }

    [BsonElement("status")]
    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("processedAt")]
    public DateTime? ProcessedAt { get; set; }

    [BsonElement("processedBy")]
    public string? ProcessedBy { get; set; }

    [BsonElement("notes")]
    public string? Notes { get; set; }
}

/// <summary>
/// Whitelist - Danh sách USB được phép của user
/// </summary>
public class WhitelistEntry
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("userId")]
    public string UserId { get; set; } = string.Empty;

    [BsonElement("serialNumber")]
    public string SerialNumber { get; set; } = string.Empty;

    [BsonElement("deviceName")]
    public string DeviceName { get; set; } = string.Empty;

    [BsonElement("addedAt")]
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("addedBy")]
    public string AddedBy { get; set; } = string.Empty;

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// User - Thông tin user/agent
/// </summary>
public class User
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("username")]
    public string Username { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("role")]
    public string Role { get; set; } = "User"; // Admin, User, Agent

    [BsonElement("machineName")]
    public string? MachineName { get; set; }

    [BsonElement("ipAddress")]
    public string? IpAddress { get; set; }

    [BsonElement("lastSeen")]
    public DateTime? LastSeen { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Audit Log - Ghi log các actions
/// </summary>
public class AuditLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("action")]
    public string Action { get; set; } = string.Empty; // USB_DETECTED, APPROVED, REJECTED, BLOCKED, UNLOCKED

    [BsonElement("details")]
    public string? Details { get; set; }

    [BsonElement("userId")]
    public string? UserId { get; set; }

    [BsonElement("machineName")]
    public string? MachineName { get; set; }

    [BsonElement("performedBy")]
    public string? PerformedBy { get; set; }

    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [BsonElement("relatedRequestId")]
    public string? RelatedRequestId { get; set; }
}
