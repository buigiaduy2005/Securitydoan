using System.Management;
using System.Runtime.InteropServices;
using UsbBlockingAgent.Models;

namespace UsbBlockingAgent.Services;

/// <summary>
/// Service để phát hiện USB qua WMI và chặn/unlock qua SetupAPI
/// </summary>
public class UsbDetectionService : IDisposable
{
    private ManagementEventWatcher? _insertWatcher;
    private ManagementEventWatcher? _removeWatcher;
    private readonly Dictionary<string, UsbDeviceInfo> _blockedDevices = new();
    
    public event EventHandler<UsbDeviceInfo>? OnUsbInserted;
    public event EventHandler<string>? OnUsbRemoved;

    public void StartWatching()
    {
        Console.WriteLine("[USB Detection] Starting USB monitoring...");

        // Watch for USB insertion
        var insertQuery = new WqlEventQuery(
            "SELECT * FROM __InstanceCreationEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_USBControllerDevice'");
        _insertWatcher = new ManagementEventWatcher(insertQuery);
        _insertWatcher.EventArrived += OnUsbDeviceInserted;
        _insertWatcher.Start();

        // Watch for USB removal
        var removeQuery = new WqlEventQuery(
            "SELECT * FROM __InstanceDeletionEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_USBControllerDevice'");
        _removeWatcher = new ManagementEventWatcher(removeQuery);
        _removeWatcher.EventArrived += OnUsbDeviceRemoved;
        _removeWatcher.Start();

        Console.WriteLine("[USB Detection] USB monitoring started.");
    }

    private void OnUsbDeviceInserted(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var targetInstance = e.NewEvent["TargetInstance"] as ManagementBaseObject;
            if (targetInstance == null) return;

            var dependent = targetInstance["Dependent"]?.ToString();
            if (string.IsNullOrEmpty(dependent)) return;

            // Extract device ID from Dependent
            var deviceId = ExtractDeviceId(dependent);
            if (string.IsNullOrEmpty(deviceId)) return;

            Console.WriteLine($"[USB Detection] USB Device connected: {deviceId}");

            // Get detailed device info
            var deviceInfo = GetUsbDeviceInfo(deviceId);
            if (deviceInfo != null)
            {
                Console.WriteLine($"[USB Detection] Device Name: {deviceInfo.DeviceName}");
                Console.WriteLine($"[USB Detection] Serial Number: {deviceInfo.SerialNumber}");
                
                OnUsbInserted?.Invoke(this, deviceInfo);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Detection] Error processing USB insertion: {ex.Message}");
        }
    }

    private void OnUsbDeviceRemoved(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var targetInstance = e.NewEvent["TargetInstance"] as ManagementBaseObject;
            if (targetInstance == null) return;

            var dependent = targetInstance["Dependent"]?.ToString();
            if (string.IsNullOrEmpty(dependent)) return;

            var deviceId = ExtractDeviceId(dependent);
            Console.WriteLine($"[USB Detection] USB Device removed: {deviceId}");
            
            OnUsbRemoved?.Invoke(this, deviceId ?? "Unknown");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Detection] Error processing USB removal: {ex.Message}");
        }
    }

    private string? ExtractDeviceId(string dependent)
    {
        // Format: \\\\COMPUTER\\root\\cimv2:Win32_PnPEntity.DeviceID="USB\\VID_..."
        var match = System.Text.RegularExpressions.Regex.Match(dependent, @"DeviceID=""(.+?)""");
        if (match.Success)
        {
            return match.Groups[1].Value.Replace("\\\\", "\\");
        }
        return null;
    }

    public UsbDeviceInfo? GetUsbDeviceInfo(string deviceId)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                $"SELECT * FROM Win32_PnPEntity WHERE DeviceID LIKE '%{deviceId.Replace("\\", "\\\\")}%'");

            foreach (var obj in searcher.Get())
            {
                var fullDeviceId = obj["DeviceID"]?.ToString() ?? "";
                var name = obj["Name"]?.ToString() ?? obj["Description"]?.ToString() ?? "Unknown USB Device";
                
                // Parse VID, PID, Serial from device ID
                // Format: USB\VID_1234&PID_5678\SERIAL123
                var parts = fullDeviceId.Split('\\');
                string? vendorId = null, productId = null, serial = "";

                if (parts.Length >= 2)
                {
                    var vidPid = parts[1];
                    var vidMatch = System.Text.RegularExpressions.Regex.Match(vidPid, @"VID_([0-9A-Fa-f]{4})");
                    var pidMatch = System.Text.RegularExpressions.Regex.Match(vidPid, @"PID_([0-9A-Fa-f]{4})");
                    
                    if (vidMatch.Success) vendorId = vidMatch.Groups[1].Value;
                    if (pidMatch.Success) productId = pidMatch.Groups[1].Value;
                }

                if (parts.Length >= 3)
                {
                    serial = parts[2];
                }

                return new UsbDeviceInfo
                {
                    DeviceId = fullDeviceId,
                    DeviceName = name,
                    SerialNumber = serial,
                    VendorId = vendorId,
                    ProductId = productId,
                    DetectedAt = DateTime.Now
                };
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Detection] Error getting device info: {ex.Message}");
        }

        return null;
    }

    /// <summary>
    /// Lấy danh sách tất cả USB storage devices hiện đang kết nối
    /// </summary>
    public List<UsbDeviceInfo> GetConnectedUsbStorageDevices()
    {
        var devices = new List<UsbDeviceInfo>();

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

            foreach (var disk in searcher.Get())
            {
                var deviceId = disk["PNPDeviceID"]?.ToString() ?? "";
                var name = disk["Model"]?.ToString() ?? "USB Storage";
                var serial = disk["SerialNumber"]?.ToString() ?? "";

                devices.Add(new UsbDeviceInfo
                {
                    DeviceId = deviceId,
                    DeviceName = name,
                    SerialNumber = serial,
                    DetectedAt = DateTime.Now
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Detection] Error listing USB devices: {ex.Message}");
        }

        return devices;
    }

    public void StopWatching()
    {
        _insertWatcher?.Stop();
        _removeWatcher?.Stop();
        Console.WriteLine("[USB Detection] USB monitoring stopped.");
    }

    public void Dispose()
    {
        StopWatching();
        _insertWatcher?.Dispose();
        _removeWatcher?.Dispose();
    }
}
