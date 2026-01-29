// ═══════════════════════════════════════════════════════════════════════════
// USB MANAGEMENT SERVICE - Điều phối xử lý USB
// Application/Services/UsbManagementService.cs
// 
// Service chính điều phối tất cả các thao tác:
// - Nhận event từ WMI Detector
// - Chặn bằng Registry Blocker + SetupDi (driver level)
// - Kiểm tra Whitelist SQLite
// - Ghi log sự kiện
// - Gửi request lên Server
// - Gửi thông báo qua Named Pipes
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Entities;
using UsbBlockingService.Core.Interfaces;
using UsbBlockingService.Infrastructure.Hardware;
using UsbBlockingService.Infrastructure.Storage;

namespace UsbBlockingService.Application.Services;

public class UsbManagementService
{
    private readonly ILogger<UsbManagementService> _logger;
    private readonly IUsbDetector _usbDetector;
    private readonly IUsbBlocker _usbBlocker;
    private readonly IWhitelistRepository _whitelistRepo;
    private readonly IApiClient _apiClient;
    private readonly ISignalRClient _signalRClient;
    private readonly INotificationSender _notificationSender;
    
    // New: Logging và SetupDi blocking
    private readonly SqliteLogRepository _logRepo;
    private readonly SetupDiUsbBlocker _setupDiBlocker;

    // Theo dõi các USB đang chờ phê duyệt
    private readonly Dictionary<string, UsbDevice> _pendingDevices = new();

    public UsbManagementService(
        ILogger<UsbManagementService> logger,
        IUsbDetector usbDetector,
        IUsbBlocker usbBlocker,
        IWhitelistRepository whitelistRepo,
        IApiClient apiClient,
        ISignalRClient signalRClient,
        INotificationSender notificationSender,
        SqliteLogRepository logRepo,
        SetupDiUsbBlocker setupDiBlocker)
    {
        _logger = logger;
        _usbDetector = usbDetector;
        _usbBlocker = usbBlocker;
        _whitelistRepo = whitelistRepo;
        _apiClient = apiClient;
        _signalRClient = signalRClient;
        _notificationSender = notificationSender;
        _logRepo = logRepo;
        _setupDiBlocker = setupDiBlocker;
    }

    /// <summary>
    /// Khởi động service và đăng ký các event handlers
    /// </summary>
    public async Task StartAsync()
    {
        _logger.LogInformation("═══════════════════════════════════════════════════════════");
        _logger.LogInformation("  USB BLOCKING SERVICE - Starting...");
        _logger.LogInformation("═══════════════════════════════════════════════════════════");

        // Đăng ký event handlers
        _usbDetector.OnUsbInserted += OnUsbInserted;
        _usbDetector.OnUsbRemoved += OnUsbRemoved;
        _signalRClient.OnCommandReceived += OnAdminCommand;

        // Bắt đầu các services
        await _notificationSender.StartAsync();
        _usbDetector.StartWatching();

        _logger.LogInformation("✓ USB Management Service started successfully!");
    }

    /// <summary>
    /// Dừng service
    /// </summary>
    public async Task StopAsync()
    {
        _usbDetector.OnUsbInserted -= OnUsbInserted;
        _usbDetector.OnUsbRemoved -= OnUsbRemoved;
        _signalRClient.OnCommandReceived -= OnAdminCommand;

        _usbDetector.StopWatching();
        await _notificationSender.StopAsync();
        await _signalRClient.DisconnectAsync();

        _logger.LogInformation("USB Management Service stopped");
    }

    // ═══════════════════════════════════════════════════════════════════════
    // USB EVENT HANDLERS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Xử lý khi phát hiện USB cắm vào
    /// </summary>
    private async void OnUsbInserted(object? sender, UsbDevice device)
    {
        try
        {
            _logger.LogInformation("═══════════════════════════════════════════════════════════");
            _logger.LogInformation("  USB DETECTED: {Name}", device.DeviceName);
            _logger.LogInformation("  Serial: {Serial}", device.SerialNumber);
            _logger.LogInformation("═══════════════════════════════════════════════════════════");

            // Log event: USB được cắm vào
            await _logRepo.LogEventAsync(new UsbLog
            {
                SerialNumber = device.SerialNumber,
                DeviceName = device.DeviceName,
                EventType = UsbEventType.Inserted,
                MachineName = Environment.MachineName,
                UserName = Environment.UserName
            });

            // Step 1: Kiểm tra whitelist LOCAL (SQLite)
            var isWhitelisted = await _whitelistRepo.IsWhitelistedAsync(device.SerialNumber);

            if (isWhitelisted)
            {
                _logger.LogInformation("✓ USB is WHITELISTED - Allowing access");
                
                // Đảm bảo USB Storage được enable
                _usbBlocker.UnblockUsbStorage();
                
                // Log event: USB được cho phép
                await _logRepo.LogEventAsync(new UsbLog
                {
                    SerialNumber = device.SerialNumber,
                    DeviceName = device.DeviceName,
                    EventType = UsbEventType.Allowed,
                    Notes = "Whitelisted device"
                });
                
                await SendNotificationAsync(
                    "USB Được phép",
                    $"{device.DeviceName}\nĐã có trong danh sách cho phép",
                    NotificationType.Success);
                
                return;
            }

            // Step 2: Chặn USB ngay lập tức
            _logger.LogWarning("⚠ USB NOT in whitelist - BLOCKING...");
            
            device.Status = UsbDeviceStatus.Blocked;
            
            // Chặn bằng Registry
            _usbBlocker.BlockAllUsbStorage();
            
            // Chặn thêm bằng SetupDi (driver level) - theo sơ đồ
            if (!string.IsNullOrEmpty(device.DeviceInstanceId))
            {
                _setupDiBlocker.DisableDevice(device.DeviceInstanceId);
            }
            
            _pendingDevices[device.SerialNumber] = device;

            // Log event: USB bị chặn
            await _logRepo.LogEventAsync(new UsbLog
            {
                SerialNumber = device.SerialNumber,
                DeviceName = device.DeviceName,
                EventType = UsbEventType.Blocked,
                Notes = "Not in whitelist"
            });

            await SendNotificationAsync(
                "⛔ USB BỊ CHẶN",
                $"{device.DeviceName}\nĐang chờ Admin phê duyệt...\nSerial: {device.SerialNumber}",
                NotificationType.Warning);

            // Step 3: Gửi request lên Server (nếu có kết nối)
            if (_apiClient.IsConnected)
            {
                device.Status = UsbDeviceStatus.PendingApproval;
                var response = await _apiClient.SendUsbRequestAsync(device);

                if (response?.Status == "ALLOWED")
                {
                    // Server cho phép ngay (có trong whitelist server)
                    await HandleUnlockDevice(device.SerialNumber, "Đã có trong whitelist server");
                }
                else
                {
                    _logger.LogInformation("Request sent to server. Waiting for admin approval...");
                }
            }
            else
            {
                _logger.LogWarning("Server not connected. USB will remain blocked.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing USB insert event");
        }
    }

    /// <summary>
    /// Xử lý khi USB được rút ra
    /// </summary>
    private void OnUsbRemoved(object? sender, string deviceId)
    {
        _logger.LogInformation("USB Removed: {DeviceId}", deviceId);
        
        // Xóa khỏi pending nếu có
        var entry = _pendingDevices.FirstOrDefault(x => x.Value.DeviceInstanceId == deviceId);
        if (!string.IsNullOrEmpty(entry.Key))
        {
            _pendingDevices.Remove(entry.Key);
        }

        // Mở lại USB Storage cho các USB khác
        if (_pendingDevices.Count == 0)
        {
            _usbBlocker.UnblockUsbStorage();
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // ADMIN COMMAND HANDLERS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Xử lý lệnh từ Admin (qua SignalR)
    /// </summary>
    private async void OnAdminCommand(object? sender, AdminCommand command)
    {
        try
        {
            _logger.LogInformation("Received command: {Command} for {Serial}", 
                command.Command, command.SerialNumber);

            switch (command.Command.ToUpper())
            {
                case "UNLOCK":
                    await HandleUnlockDevice(command.SerialNumber, command.Message);
                    break;

                case "BLOCK":
                    await HandleBlockDevice(command.SerialNumber, command.EjectDevice, command.Message);
                    break;

                case "REVOKE":
                    await HandleRevokeDevice(command.SerialNumber);
                    break;

                case "SYNC":
                    await SyncWhitelistFromServerAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing admin command");
        }
    }

    /// <summary>
    /// Mở khóa USB (Admin approve)
    /// </summary>
    private async Task HandleUnlockDevice(string serialNumber, string? message)
    {
        _logger.LogInformation("✓ UNLOCKING USB: {Serial}", serialNumber);

        // Mở USB Storage
        _usbBlocker.UnblockUsbStorage();

        // Thêm vào whitelist local
        await _whitelistRepo.AddAsync(new WhitelistEntry
        {
            SerialNumber = serialNumber,
            DeviceName = _pendingDevices.GetValueOrDefault(serialNumber)?.DeviceName ?? "Unknown",
            ApprovedBy = "Admin",
            ApprovedAt = DateTime.Now,
            IsSyncedFromServer = true
        });

        // Xóa khỏi pending
        if (_pendingDevices.Remove(serialNumber, out var device))
        {
            device.Status = UsbDeviceStatus.Allowed;
        }

        // Thông báo user
        await SendNotificationAsync(
            "✓ USB Được phép",
            $"Admin đã phê duyệt USB\n{message ?? "Bạn có thể sử dụng USB bình thường"}",
            NotificationType.Success);
    }

    /// <summary>
    /// Từ chối USB (Admin reject)
    /// </summary>
    private async Task HandleBlockDevice(string serialNumber, bool eject, string? message)
    {
        _logger.LogInformation("✗ REJECTING USB: {Serial}", serialNumber);

        // Eject thiết bị nếu được yêu cầu
        if (eject && _pendingDevices.TryGetValue(serialNumber, out var device))
        {
            _usbBlocker.EjectDevice(device.DeviceInstanceId);
        }

        // Xóa khỏi pending
        _pendingDevices.Remove(serialNumber);

        // Thông báo user
        await SendNotificationAsync(
            "✗ USB Bị từ chối",
            $"Admin đã từ chối USB\n{message ?? "Vui lòng rút USB ra"}",
            NotificationType.Error);
    }

    /// <summary>
    /// Thu hồi quyền USB (Admin revoke)
    /// Lần sau cắm USB sẽ bị chặn như mới
    /// </summary>
    private async Task HandleRevokeDevice(string serialNumber)
    {
        _logger.LogInformation("REVOKING USB: {Serial}", serialNumber);

        // Xóa khỏi whitelist local
        await _whitelistRepo.RemoveAsync(serialNumber);

        // Thông báo (lần sau user cắm sẽ bị chặn)
        _logger.LogInformation("USB {Serial} removed from whitelist", serialNumber);
    }

    /// <summary>
    /// Đồng bộ whitelist từ server về local
    /// </summary>
    public async Task SyncWhitelistFromServerAsync()
    {
        try
        {
            _logger.LogInformation("Syncing whitelist from server...");
            var serverWhitelist = await _apiClient.GetWhitelistAsync();
            await _whitelistRepo.SyncFromServerAsync(serverWhitelist);
            _logger.LogInformation("✓ Whitelist synced successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to sync whitelist");
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // HELPERS
    // ═══════════════════════════════════════════════════════════════════════

    private async Task SendNotificationAsync(string title, string message, NotificationType type)
    {
        await _notificationSender.SendNotificationAsync(new NotificationMessage
        {
            Title = title,
            Message = message,
            Type = type,
            DurationMs = 5000
        });
    }
}
