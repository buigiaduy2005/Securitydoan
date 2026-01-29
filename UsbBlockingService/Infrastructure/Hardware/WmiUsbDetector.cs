// ═══════════════════════════════════════════════════════════════════════════
// WMI USB DETECTOR - Phát hiện USB bằng WMI Events
// Infrastructure/Hardware/WmiUsbDetector.cs
// 
// Sử dụng Win32_DeviceChangeEvent để lắng nghe sự kiện cắm/rút USB
// Không dùng vòng lặp polling -> Tiết kiệm CPU
// ═══════════════════════════════════════════════════════════════════════════

using System.Management;
using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Entities;
using UsbBlockingService.Core.Interfaces;

namespace UsbBlockingService.Infrastructure.Hardware;

public class WmiUsbDetector : IUsbDetector
{
    private readonly ILogger<WmiUsbDetector> _logger;
    private ManagementEventWatcher? _insertWatcher;
    private ManagementEventWatcher? _removeWatcher;
    private readonly HashSet<string> _knownDevices = new();

    public event EventHandler<UsbDevice>? OnUsbInserted;
    public event EventHandler<string>? OnUsbRemoved;

    public WmiUsbDetector(ILogger<WmiUsbDetector> logger)
    {
        _logger = logger;
    }

    public void StartWatching()
    {
        try
        {
            // Khởi tạo danh sách USB hiện có
            InitializeKnownDevices();

            // Watcher cho sự kiện thiết bị thay đổi
            var insertQuery = new WqlEventQuery(
                "SELECT * FROM __InstanceCreationEvent WITHIN 2 " +
                "WHERE TargetInstance ISA 'Win32_USBControllerDevice'");

            _insertWatcher = new ManagementEventWatcher(insertQuery);
            _insertWatcher.EventArrived += OnDeviceInserted;
            _insertWatcher.Start();

            var removeQuery = new WqlEventQuery(
                "SELECT * FROM __InstanceDeletionEvent WITHIN 2 " +
                "WHERE TargetInstance ISA 'Win32_USBControllerDevice'");

            _removeWatcher = new ManagementEventWatcher(removeQuery);
            _removeWatcher.EventArrived += OnDeviceRemoved;
            _removeWatcher.Start();

            _logger.LogInformation("✓ WMI USB Detector started - Listening for USB events");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to start WMI USB Detector");
            throw;
        }
    }

    public void StopWatching()
    {
        _insertWatcher?.Stop();
        _removeWatcher?.Stop();
        _logger.LogInformation("WMI USB Detector stopped");
    }

    private void InitializeKnownDevices()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

            foreach (ManagementObject disk in searcher.Get())
            {
                var pnpDeviceId = disk["PNPDeviceID"]?.ToString();
                if (!string.IsNullOrEmpty(pnpDeviceId))
                {
                    _knownDevices.Add(pnpDeviceId);
                }
            }

            _logger.LogInformation("Found {Count} existing USB devices", _knownDevices.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not enumerate existing USB devices");
        }
    }

    private void OnDeviceInserted(object sender, EventArrivedEventArgs e)
    {
        try
        {
            // Delay nhỏ để Windows kịp khởi tạo thiết bị
            Thread.Sleep(1000);

            // Lấy thông tin USB mới cắm
            var newDevice = GetNewUsbStorageDevice();
            if (newDevice != null)
            {
                _logger.LogInformation("USB Inserted: {Name} (Serial: {Serial})", 
                    newDevice.DeviceName, newDevice.SerialNumber);
                OnUsbInserted?.Invoke(this, newDevice);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing USB insert event");
        }
    }

    private void OnDeviceRemoved(object sender, EventArrivedEventArgs e)
    {
        try
        {
            // Kiểm tra thiết bị nào đã bị rút
            var currentDevices = new HashSet<string>();
            
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

            foreach (ManagementObject disk in searcher.Get())
            {
                var pnpDeviceId = disk["PNPDeviceID"]?.ToString();
                if (!string.IsNullOrEmpty(pnpDeviceId))
                {
                    currentDevices.Add(pnpDeviceId);
                }
            }

            foreach (var deviceId in _knownDevices)
            {
                if (!currentDevices.Contains(deviceId))
                {
                    _logger.LogInformation("USB Removed: {DeviceId}", deviceId);
                    OnUsbRemoved?.Invoke(this, deviceId);
                }
            }

            _knownDevices.Clear();
            foreach (var id in currentDevices)
            {
                _knownDevices.Add(id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing USB remove event");
        }
    }

    private UsbDevice? GetNewUsbStorageDevice()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

            foreach (ManagementObject disk in searcher.Get())
            {
                var pnpDeviceId = disk["PNPDeviceID"]?.ToString() ?? string.Empty;
                
                // Kiểm tra nếu là thiết bị mới
                if (!_knownDevices.Contains(pnpDeviceId))
                {
                    _knownDevices.Add(pnpDeviceId);

                    var device = new UsbDevice
                    {
                        DeviceInstanceId = pnpDeviceId,
                        DeviceName = disk["Model"]?.ToString() ?? "Unknown USB Device",
                        SerialNumber = ExtractSerialNumber(pnpDeviceId),
                        VendorId = ExtractVendorId(pnpDeviceId),
                        ProductId = ExtractProductId(pnpDeviceId),
                        DriveLetter = GetDriveLetter(disk),
                        DetectedAt = DateTime.Now,
                        Status = UsbDeviceStatus.Detected
                    };

                    return device;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting USB device info");
        }

        return null;
    }

    private string GetDriveLetter(ManagementObject disk)
    {
        try
        {
            foreach (ManagementObject partition in disk.GetRelated("Win32_DiskPartition"))
            {
                foreach (ManagementObject logical in partition.GetRelated("Win32_LogicalDisk"))
                {
                    return logical["DeviceID"]?.ToString() ?? string.Empty;
                }
            }
        }
        catch { }
        return string.Empty;
    }

    private string ExtractSerialNumber(string pnpDeviceId)
    {
        // Format: USBSTOR\DISK&VEN_XXX&PROD_XXX&REV_XXX\SERIAL
        var parts = pnpDeviceId.Split('\\');
        return parts.Length > 2 ? parts[2] : "UNKNOWN";
    }

    private string ExtractVendorId(string pnpDeviceId)
    {
        var match = System.Text.RegularExpressions.Regex.Match(pnpDeviceId, @"VID_([0-9A-Fa-f]{4})");
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string ExtractProductId(string pnpDeviceId)
    {
        var match = System.Text.RegularExpressions.Regex.Match(pnpDeviceId, @"PID_([0-9A-Fa-f]{4})");
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    public void Dispose()
    {
        StopWatching();
        _insertWatcher?.Dispose();
        _removeWatcher?.Dispose();
    }
}
