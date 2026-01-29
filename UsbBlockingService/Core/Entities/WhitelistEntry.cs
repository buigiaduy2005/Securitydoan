// ═══════════════════════════════════════════════════════════════════════════
// WHITELIST ENTRY ENTITY - USB được phép sử dụng
// ═══════════════════════════════════════════════════════════════════════════

namespace UsbBlockingService.Core.Entities;

/// <summary>
/// Một mục trong danh sách whitelist
/// USB có SerialNumber nằm trong whitelist sẽ không bị chặn
/// </summary>
public class WhitelistEntry
{
    /// <summary>
    /// ID tự tăng trong SQLite
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Serial Number của USB - Khóa chính để nhận dạng
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;

    /// <summary>
    /// Tên thiết bị (để hiển thị)
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>
    /// ID của Admin đã phê duyệt
    /// </summary>
    public string ApprovedBy { get; set; } = string.Empty;

    /// <summary>
    /// Thời điểm được phê duyệt
    /// </summary>
    public DateTime ApprovedAt { get; set; }

    /// <summary>
    /// Thời điểm hết hạn (null = vĩnh viễn)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Ghi chú của Admin
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Đồng bộ từ Server hay không
    /// </summary>
    public bool IsSyncedFromServer { get; set; }

    /// <summary>
    /// Kiểm tra whitelist còn hiệu lực không
    /// </summary>
    public bool IsValid => ExpiresAt == null || ExpiresAt > DateTime.Now;
}
