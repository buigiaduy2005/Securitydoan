// ═══════════════════════════════════════════════════════════════════════════
// AGENT - Thông tin máy tính/Agent
// Models/Agent.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UsbBlockingApi.Models;

public class Agent
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// <summary>
    /// ID đăng nhập của Agent
    /// </summary>
    public string AgentId { get; set; } = string.Empty;

    /// <summary>
    /// Password (hashed)
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Tên máy tính
    /// </summary>
    public string MachineName { get; set; } = string.Empty;

    /// <summary>
    /// Địa chỉ IP
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Thuộc nhóm nào
    /// </summary>
    public string? GroupId { get; set; }

    /// <summary>
    /// Trạng thái: Online, Offline
    /// </summary>
    public string Status { get; set; } = "Offline";

    /// <summary>
    /// Lần kết nối cuối
    /// </summary>
    public DateTime? LastSeen { get; set; }

    /// <summary>
    /// Phiên bản Agent
    /// </summary>
    public string? AgentVersion { get; set; }

    /// <summary>
    /// Hệ điều hành
    /// </summary>
    public string? OsVersion { get; set; }

    /// <summary>
    /// Ngày đăng ký
    /// </summary>
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Agent có được phép hoạt động không
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}
