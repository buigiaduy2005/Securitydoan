// ═══════════════════════════════════════════════════════════════════════════
// INTERFACES - Định nghĩa các hợp đồng (Contracts)
// Tầng Core KHÔNG phụ thuộc vào tầng Infrastructure
// ═══════════════════════════════════════════════════════════════════════════

using UsbBlockingService.Core.Entities;

namespace UsbBlockingService.Core.Interfaces;

// ═══════════════════════════════════════════════════════════════════════════
// HARDWARE INTERFACES - Giao tiếp với phần cứng
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Interface phát hiện USB cắm/rút
/// Implemented by: Infrastructure/Hardware/WmiUsbDetector.cs
/// </summary>
public interface IUsbDetector : IDisposable
{
    /// <summary>
    /// Bắt đầu theo dõi sự kiện USB
    /// </summary>
    void StartWatching();

    /// <summary>
    /// Dừng theo dõi
    /// </summary>
    void StopWatching();

    /// <summary>
    /// Event khi phát hiện USB cắm vào
    /// </summary>
    event EventHandler<UsbDevice>? OnUsbInserted;

    /// <summary>
    /// Event khi USB được rút ra
    /// </summary>
    event EventHandler<string>? OnUsbRemoved;
}

/// <summary>
/// Interface chặn/mở khóa USB
/// Implemented by: Infrastructure/Hardware/RegistryUsbBlocker.cs
/// </summary>
public interface IUsbBlocker
{
    /// <summary>
    /// Chặn tất cả USB Storage (USBSTOR)
    /// </summary>
    bool BlockAllUsbStorage();

    /// <summary>
    /// Mở khóa USB Storage
    /// </summary>
    bool UnblockUsbStorage();

    /// <summary>
    /// Eject một USB cụ thể khỏi hệ thống
    /// </summary>
    bool EjectDevice(string deviceInstanceId);

    /// <summary>
    /// Kiểm tra USBSTOR đang bị chặn không
    /// </summary>
    bool IsUsbStorageBlocked();
}

// ═══════════════════════════════════════════════════════════════════════════
// STORAGE INTERFACES - Lưu trữ dữ liệu
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Interface quản lý whitelist local (SQLite)
/// Implemented by: Infrastructure/Storage/SqliteWhitelistRepository.cs
/// </summary>
public interface IWhitelistRepository
{
    /// <summary>
    /// Kiểm tra Serial có trong whitelist không
    /// </summary>
    Task<bool> IsWhitelistedAsync(string serialNumber);

    /// <summary>
    /// Thêm USB vào whitelist
    /// </summary>
    Task AddAsync(WhitelistEntry entry);

    /// <summary>
    /// Xóa USB khỏi whitelist (khi Admin revoke)
    /// </summary>
    Task RemoveAsync(string serialNumber);

    /// <summary>
    /// Lấy tất cả whitelist entries
    /// </summary>
    Task<IEnumerable<WhitelistEntry>> GetAllAsync();

    /// <summary>
    /// Đồng bộ whitelist từ server về local
    /// </summary>
    Task SyncFromServerAsync(IEnumerable<WhitelistEntry> entries);
}

// ═══════════════════════════════════════════════════════════════════════════
// NETWORK INTERFACES - Giao tiếp với Server
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Interface gửi request lên server
/// Implemented by: Infrastructure/Network/ApiClient.cs
/// </summary>
public interface IApiClient
{
    /// <summary>
    /// Đăng nhập Agent lên Server
    /// </summary>
    Task<bool> LoginAsync(string agentId, string password, string machineName, string ipAddress);

    /// <summary>
    /// Gửi yêu cầu cấp quyền USB
    /// </summary>
    Task<UsbRequestResponse?> SendUsbRequestAsync(UsbDevice device);

    /// <summary>
    /// Lấy whitelist từ server
    /// </summary>
    Task<IEnumerable<WhitelistEntry>> GetWhitelistAsync();

    /// <summary>
    /// Agent có đang kết nối server không
    /// </summary>
    bool IsConnected { get; }
}

/// <summary>
/// Interface nhận lệnh real-time từ server
/// Implemented by: Infrastructure/Network/SignalRClient.cs
/// </summary>
public interface ISignalRClient : IAsyncDisposable
{
    /// <summary>
    /// Kết nối đến SignalR Hub
    /// </summary>
    Task ConnectAsync(string token);

    /// <summary>
    /// Ngắt kết nối
    /// </summary>
    Task DisconnectAsync();

    /// <summary>
    /// Event khi nhận lệnh từ Admin
    /// </summary>
    event EventHandler<AdminCommand>? OnCommandReceived;

    /// <summary>
    /// Trạng thái kết nối
    /// </summary>
    bool IsConnected { get; }
}

// ═══════════════════════════════════════════════════════════════════════════
// IPC INTERFACES - Giao tiếp nội bộ (Service <-> Tray App)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Interface gửi thông báo đến Tray App
/// Implemented by: Infrastructure/IPC/NamedPipeServer.cs
/// </summary>
public interface INotificationSender
{
    /// <summary>
    /// Gửi thông báo hiển thị lên màn hình user
    /// </summary>
    Task SendNotificationAsync(NotificationMessage message);

    /// <summary>
    /// Bắt đầu lắng nghe kết nối từ Tray App
    /// </summary>
    Task StartAsync();

    /// <summary>
    /// Dừng server
    /// </summary>
    Task StopAsync();
}

// ═══════════════════════════════════════════════════════════════════════════
// DTOs - Data Transfer Objects
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Response từ server khi gửi USB request
/// </summary>
public class UsbRequestResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // PENDING, ALLOWED, REJECTED
}

/// <summary>
/// Lệnh từ Admin (qua SignalR)
/// </summary>
public class AdminCommand
{
    public string Command { get; set; } = string.Empty; // UNLOCK, BLOCK, REVOKE
    public string SerialNumber { get; set; } = string.Empty;
    public string? Message { get; set; }
    public bool EjectDevice { get; set; }
}

/// <summary>
/// Thông báo gửi đến Tray App
/// </summary>
public class NotificationMessage
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public int DurationMs { get; set; } = 5000;
}

/// <summary>
/// Loại thông báo
/// </summary>
public enum NotificationType
{
    Info,
    Warning,
    Error,
    Success
}
