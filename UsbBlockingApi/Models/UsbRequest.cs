// ═══════════════════════════════════════════════════════════════════════════
// USB REQUEST - Yêu cầu cấp quyền USB
// Models/UsbRequest.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UsbBlockingApi.Models;

public class UsbRequest
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string? VendorId { get; set; }
    public string? ProductId { get; set; }
    
    /// <summary>
    /// Agent gửi request
    /// </summary>
    public string AgentId { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    
    /// <summary>
    /// User đang đăng nhập trên máy
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Thời điểm request
    /// </summary>
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Trạng thái: Pending, Approved, Rejected
    /// </summary>
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Admin xử lý
    /// </summary>
    public string? ProcessedBy { get; set; }

    /// <summary>
    /// Thời điểm xử lý
    /// </summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    /// Lý do từ chối (nếu reject)
    /// </summary>
    public string? RejectReason { get; set; }

    /// <summary>
    /// Thời gian cho phép (nếu approve), null = vĩnh viễn
    /// </summary>
    public int? ApprovalDurationHours { get; set; }
}
