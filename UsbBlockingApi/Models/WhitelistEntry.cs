// ═══════════════════════════════════════════════════════════════════════════
// WHITELIST ENTRY - Server side
// Models/WhitelistEntry.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UsbBlockingApi.Models;

public class WhitelistEntry
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// <summary>
    /// Serial Number của USB
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;

    /// <summary>
    /// Tên thiết bị
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>
    /// Vendor ID
    /// </summary>
    public string? VendorId { get; set; }

    /// <summary>
    /// Product ID
    /// </summary>
    public string? ProductId { get; set; }

    /// <summary>
    /// Admin đã phê duyệt
    /// </summary>
    public string ApprovedBy { get; set; } = string.Empty;

    /// <summary>
    /// Thời điểm phê duyệt
    /// </summary>
    public DateTime ApprovedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Thời điểm hết hạn (null = vĩnh viễn)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Ghi chú
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Áp dụng cho tất cả máy hay chỉ máy cụ thể
    /// </summary>
    public bool IsGlobal { get; set; } = true;

    /// <summary>
    /// Danh sách AgentId/MachineName được phép (nếu không global)
    /// </summary>
    public List<string>? AllowedAgents { get; set; }

    /// <summary>
    /// Trạng thái: Active, Revoked
    /// </summary>
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Thời điểm thu hồi (nếu có)
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Admin thu hồi
    /// </summary>
    public string? RevokedBy { get; set; }
}
