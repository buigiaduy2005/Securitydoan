// ═══════════════════════════════════════════════════════════════════════════
// REGISTRY USB BLOCKER - Chặn USB bằng Registry + P/Invoke
// Infrastructure/Hardware/RegistryUsbBlocker.cs
// 
// Sử dụng 2 kỹ thuật:
// 1. Registry USBSTOR Start = 4 (Disabled) để chặn driver
// 2. P/Invoke CM_Request_Device_Eject để eject USB
// ═══════════════════════════════════════════════════════════════════════════

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using UsbBlockingService.Core.Interfaces;

namespace UsbBlockingService.Infrastructure.Hardware;

public class RegistryUsbBlocker : IUsbBlocker
{
    private readonly ILogger<RegistryUsbBlocker> _logger;
    
    // Registry path để điều khiển USBSTOR driver
    private const string USBSTOR_KEY = @"SYSTEM\CurrentControlSet\Services\USBSTOR";
    private const string START_VALUE = "Start";
    
    // Giá trị Start:
    // 3 = Manual (Enabled) - Windows sẽ load driver khi cắm USB
    // 4 = Disabled - Windows không load driver -> USB không hoạt động
    private const int USBSTOR_ENABLED = 3;
    private const int USBSTOR_DISABLED = 4;

    public RegistryUsbBlocker(ILogger<RegistryUsbBlocker> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Chặn tất cả USB Storage bằng cách disable USBSTOR driver
    /// </summary>
    public bool BlockAllUsbStorage()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(USBSTOR_KEY, writable: true);
            if (key == null)
            {
                _logger.LogError("Cannot open USBSTOR registry key");
                return false;
            }

            key.SetValue(START_VALUE, USBSTOR_DISABLED, RegistryValueKind.DWord);
            _logger.LogInformation("✓ USB Storage BLOCKED (Registry USBSTOR Start=4)");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to block USB Storage via Registry");
            return false;
        }
    }

    /// <summary>
    /// Mở khóa USB Storage
    /// </summary>
    public bool UnblockUsbStorage()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(USBSTOR_KEY, writable: true);
            if (key == null)
            {
                _logger.LogError("Cannot open USBSTOR registry key");
                return false;
            }

            key.SetValue(START_VALUE, USBSTOR_ENABLED, RegistryValueKind.DWord);
            _logger.LogInformation("✓ USB Storage UNBLOCKED (Registry USBSTOR Start=3)");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to unblock USB Storage via Registry");
            return false;
        }
    }

    /// <summary>
    /// Kiểm tra USBSTOR đang bị chặn không
    /// </summary>
    public bool IsUsbStorageBlocked()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(USBSTOR_KEY);
            if (key == null) return false;

            var value = key.GetValue(START_VALUE);
            return value != null && (int)value == USBSTOR_DISABLED;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Eject (tháo an toàn) một USB khỏi hệ thống
    /// Sử dụng P/Invoke gọi CM_Request_Device_Eject
    /// </summary>
    public bool EjectDevice(string deviceInstanceId)
    {
        try
        {
            // Lấy Device Instance Handle
            var result = CM_Locate_DevNode(out IntPtr devInst, deviceInstanceId, 0);
            if (result != 0)
            {
                _logger.LogWarning("CM_Locate_DevNode failed for {DeviceId}", deviceInstanceId);
                return false;
            }

            // Lấy Parent (USB Hub)
            result = CM_Get_Parent(out IntPtr parentDevInst, devInst, 0);
            if (result != 0)
            {
                _logger.LogWarning("CM_Get_Parent failed");
                return false;
            }

            // Eject từ parent
            result = CM_Request_Device_Eject(parentDevInst, out int vetoType, IntPtr.Zero, 0, 0);
            if (result != 0)
            {
                _logger.LogWarning("CM_Request_Device_Eject failed with code {Result}", result);
                return false;
            }

            _logger.LogInformation("✓ Device ejected successfully: {DeviceId}", deviceInstanceId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to eject device: {DeviceId}", deviceInstanceId);
            return false;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // P/Invoke Declarations - Gọi Windows API
    // ═══════════════════════════════════════════════════════════════════════

    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNode(
        out IntPtr pdnDevInst,
        string pDeviceID,
        int ulFlags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern int CM_Get_Parent(
        out IntPtr pdnDevInst,
        IntPtr dnDevInst,
        int ulFlags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern int CM_Request_Device_Eject(
        IntPtr dnDevInst,
        out int pVetoType,
        IntPtr pszVetoName,
        int ulNameLength,
        int ulFlags);
}
