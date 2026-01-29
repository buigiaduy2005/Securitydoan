// ═══════════════════════════════════════════════════════════════════════════
// USB DEVICE ENTITY - Core Business Object
// Thực thể đại diện cho một thiết bị USB được phát hiện
// ═══════════════════════════════════════════════════════════════════════════

namespace UsbBlockingService.Core.Entities;

/// <summary>
/// Đại diện cho một thiết bị USB với đầy đủ thông tin nhận dạng
/// </summary>
public class UsbDevice
{
    /// <summary>
    /// Device Instance ID từ Windows (duy nhất trong hệ thống)
    /// Ví dụ: USB\VID_0781&PID_5567\4C530000231017118193
    /// </summary>
    public string DeviceInstanceId { get; set; } = string.Empty;

    /// <summary>
    /// Serial Number - Mã định danh duy nhất của USB
    /// Dùng làm khóa chính để quản lý whitelist
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;

    /// <summary>
    /// Tên hiển thị của thiết bị
    /// Ví dụ: "SanDisk Cruzer Blade USB Device"
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>
    /// Vendor ID (Mã nhà sản xuất)
    /// Ví dụ: "0781" = SanDisk
    /// </summary>
    public string VendorId { get; set; } = string.Empty;

    /// <summary>
    /// Product ID (Mã sản phẩm)
    /// </summary>
    public string ProductId { get; set; } = string.Empty;

    /// <summary>
    /// Drive Letter nếu là USB Storage
    /// Ví dụ: "E:", "F:"
    /// </summary>
    public string? DriveLetter { get; set; }

    /// <summary>
    /// Thời điểm phát hiện USB cắm vào
    /// </summary>
    public DateTime DetectedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Trạng thái hiện tại của thiết bị
    /// </summary>
    public UsbDeviceStatus Status { get; set; } = UsbDeviceStatus.Detected;
}

/// <summary>
/// Trạng thái của thiết bị USB trong hệ thống
/// </summary>
public enum UsbDeviceStatus
{
    /// <summary>Vừa phát hiện, chưa xử lý</summary>
    Detected,
    
    /// <summary>Đã bị chặn bởi Service</summary>
    Blocked,
    
    /// <summary>Đang chờ Admin phê duyệt</summary>
    PendingApproval,
    
    /// <summary>Đã được cho phép (trong whitelist)</summary>
    Allowed,
    
    /// <summary>Đã bị từ chối bởi Admin</summary>
    Rejected,
    
    /// <summary>Thiết bị đã rút ra</summary>
    Removed
}
