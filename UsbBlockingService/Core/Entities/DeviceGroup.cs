// ═══════════════════════════════════════════════════════════════════════════
// DEVICE GROUP ENTITY - Quản lý nhóm thiết bị/chính sách
// Core/Entities/DeviceGroup.cs
// ═══════════════════════════════════════════════════════════════════════════

namespace UsbBlockingService.Core.Entities;

/// <summary>
/// Nhóm thiết bị để áp dụng chính sách
/// Ví dụ: "Phòng Kế toán", "Phòng IT", "Ban Giám đốc"
/// </summary>
public class DeviceGroup
{
    public long Id { get; set; }
    
    /// <summary>
    /// Tên nhóm
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Mô tả
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Chính sách mặc định cho nhóm
    /// </summary>
    public GroupPolicy Policy { get; set; } = GroupPolicy.BlockAll;
    
    /// <summary>
    /// Danh sách máy tính trong nhóm (theo MachineName)
    /// </summary>
    public List<string> MachineNames { get; set; } = new();
    
    /// <summary>
    /// Ngày tạo
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>
/// Chính sách cho nhóm
/// </summary>
public enum GroupPolicy
{
    /// <summary>Chặn tất cả USB, phải xin phép</summary>
    BlockAll,
    
    /// <summary>Cho phép tất cả USB (không khuyến khích)</summary>
    AllowAll,
    
    /// <summary>Chỉ cho phép USB trong whitelist</summary>
    WhitelistOnly,
    
    /// <summary>Cho phép nhưng ghi log</summary>
    AllowWithLogging
}
