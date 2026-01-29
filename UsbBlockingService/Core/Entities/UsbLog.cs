// ═══════════════════════════════════════════════════════════════════════════
// USB LOG ENTITY - Lưu lịch sử cắm/rút USB
// Core/Entities/UsbLog.cs
// ═══════════════════════════════════════════════════════════════════════════

namespace UsbBlockingService.Core.Entities;

/// <summary>
/// Bản ghi log mỗi lần cắm/rút USB
/// </summary>
public class UsbLog
{
    public long Id { get; set; }
    
    /// <summary>
    /// Serial Number của USB
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;
    
    /// <summary>
    /// Tên thiết bị
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;
    
    /// <summary>
    /// Loại sự kiện: Inserted, Removed, Blocked, Allowed, Rejected
    /// </summary>
    public UsbEventType EventType { get; set; }
    
    /// <summary>
    /// Tên máy tính
    /// </summary>
    public string MachineName { get; set; } = string.Empty;
    
    /// <summary>
    /// Tên người dùng đang đăng nhập
    /// </summary>
    public string UserName { get; set; } = string.Empty;
    
    /// <summary>
    /// Thời điểm xảy ra sự kiện
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;
    
    /// <summary>
    /// Ghi chú thêm
    /// </summary>
    public string? Notes { get; set; }
    
    /// <summary>
    /// Đã đồng bộ lên server chưa
    /// </summary>
    public bool IsSynced { get; set; }
}

/// <summary>
/// Loại sự kiện USB
/// </summary>
public enum UsbEventType
{
    /// <summary>USB được cắm vào</summary>
    Inserted,
    
    /// <summary>USB được rút ra</summary>
    Removed,
    
    /// <summary>USB bị chặn (không có trong whitelist)</summary>
    Blocked,
    
    /// <summary>USB được cho phép (có trong whitelist)</summary>
    Allowed,
    
    /// <summary>USB bị Admin từ chối</summary>
    Rejected,
    
    /// <summary>USB được Admin phê duyệt</summary>
    Approved,
    
    /// <summary>Quyền USB bị thu hồi</summary>
    Revoked
}
