// ═══════════════════════════════════════════════════════════════════════════
// SETUPDI USB BLOCKER - Chặn USB ở tầng Driver (theo sơ đồ)
// Infrastructure/Hardware/SetupDiUsbBlocker.cs
// 
// Sử dụng SetupDiCallClassInstaller để disable USB driver
// Đây là cách chặn "sâu" hơn Registry
// ═══════════════════════════════════════════════════════════════════════════

using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;

namespace UsbBlockingService.Infrastructure.Hardware;

public class SetupDiUsbBlocker
{
    private readonly ILogger<SetupDiUsbBlocker> _logger;

    // Device class GUIDs
    // Device class GUIDs
    private static Guid GUID_DEVCLASS_USB = new("36FC9E60-C465-11CF-8056-444553540000");
    private static Guid GUID_DEVCLASS_DISKDRIVE = new("4D36E967-E325-11CE-BFC1-08002BE10318");

    public SetupDiUsbBlocker(ILogger<SetupDiUsbBlocker> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Disable một USB device cụ thể bằng SetupDi API
    /// </summary>
    public bool DisableDevice(string deviceInstanceId)
    {
        try
        {
            _logger.LogInformation("Disabling device: {DeviceId}", deviceInstanceId);

            // Lấy device info set
            IntPtr deviceInfoSet = SetupDiGetClassDevs(
                IntPtr.Zero,
                deviceInstanceId,
                IntPtr.Zero,
                DIGCF_ALLCLASSES | DIGCF_DEVICEINTERFACE);

            if (deviceInfoSet == INVALID_HANDLE_VALUE)
            {
                _logger.LogError("Failed to get device info set");
                return false;
            }

            try
            {
                // Lấy device info data
                SP_DEVINFO_DATA deviceInfoData = new()
                {
                    cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>()
                };

                if (!SetupDiEnumDeviceInfo(deviceInfoSet, 0, ref deviceInfoData))
                {
                    _logger.LogError("Failed to enumerate device info");
                    return false;
                }

                // Disable device
                SP_PROPCHANGE_PARAMS propChangeParams = new()
                {
                    ClassInstallHeader = new SP_CLASSINSTALL_HEADER
                    {
                        cbSize = Marshal.SizeOf<SP_CLASSINSTALL_HEADER>(),
                        InstallFunction = DIF_PROPERTYCHANGE
                    },
                    StateChange = DICS_DISABLE,
                    Scope = DICS_FLAG_CONFIGSPECIFIC,
                    HwProfile = 0
                };

                // Set class install params
                if (!SetupDiSetClassInstallParams(
                    deviceInfoSet,
                    ref deviceInfoData,
                    ref propChangeParams,
                    Marshal.SizeOf<SP_PROPCHANGE_PARAMS>()))
                {
                    var error = Marshal.GetLastWin32Error();
                    _logger.LogError("SetupDiSetClassInstallParams failed: {Error}", error);
                    return false;
                }

                // Call class installer to apply change
                if (!SetupDiCallClassInstaller(DIF_PROPERTYCHANGE, deviceInfoSet, ref deviceInfoData))
                {
                    var error = Marshal.GetLastWin32Error();
                    _logger.LogError("SetupDiCallClassInstaller failed: {Error}", error);
                    return false;
                }

                _logger.LogInformation("✓ Device disabled successfully: {DeviceId}", deviceInstanceId);
                return true;
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling device: {DeviceId}", deviceInstanceId);
            return false;
        }
    }

    /// <summary>
    /// Enable lại một USB device
    /// </summary>
    public bool EnableDevice(string deviceInstanceId)
    {
        try
        {
            _logger.LogInformation("Enabling device: {DeviceId}", deviceInstanceId);

            IntPtr deviceInfoSet = SetupDiGetClassDevs(
                IntPtr.Zero,
                deviceInstanceId,
                IntPtr.Zero,
                DIGCF_ALLCLASSES | DIGCF_DEVICEINTERFACE);

            if (deviceInfoSet == INVALID_HANDLE_VALUE)
            {
                return false;
            }

            try
            {
                SP_DEVINFO_DATA deviceInfoData = new()
                {
                    cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>()
                };

                if (!SetupDiEnumDeviceInfo(deviceInfoSet, 0, ref deviceInfoData))
                {
                    return false;
                }

                SP_PROPCHANGE_PARAMS propChangeParams = new()
                {
                    ClassInstallHeader = new SP_CLASSINSTALL_HEADER
                    {
                        cbSize = Marshal.SizeOf<SP_CLASSINSTALL_HEADER>(),
                        InstallFunction = DIF_PROPERTYCHANGE
                    },
                    StateChange = DICS_ENABLE,
                    Scope = DICS_FLAG_CONFIGSPECIFIC,
                    HwProfile = 0
                };

                if (!SetupDiSetClassInstallParams(
                    deviceInfoSet,
                    ref deviceInfoData,
                    ref propChangeParams,
                    Marshal.SizeOf<SP_PROPCHANGE_PARAMS>()))
                {
                    return false;
                }

                if (!SetupDiCallClassInstaller(DIF_PROPERTYCHANGE, deviceInfoSet, ref deviceInfoData))
                {
                    return false;
                }

                _logger.LogInformation("✓ Device enabled successfully: {DeviceId}", deviceInstanceId);
                return true;
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enabling device: {DeviceId}", deviceInstanceId);
            return false;
        }
    }

    /// <summary>
    /// Liệt kê tất cả USB Storage devices
    /// </summary>
    public List<string> GetAllUsbStorageDevices()
    {
        var devices = new List<string>();

        try
        {
            IntPtr deviceInfoSet = SetupDiGetClassDevs(
                ref GUID_DEVCLASS_DISKDRIVE,
                IntPtr.Zero,
                IntPtr.Zero,
                DIGCF_PRESENT);

            if (deviceInfoSet == INVALID_HANDLE_VALUE)
            {
                return devices;
            }

            try
            {
                int index = 0;
                SP_DEVINFO_DATA deviceInfoData = new()
                {
                    cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>()
                };

                while (SetupDiEnumDeviceInfo(deviceInfoSet, index++, ref deviceInfoData))
                {
                    var buffer = new StringBuilder(256);
                    if (SetupDiGetDeviceInstanceId(deviceInfoSet, ref deviceInfoData, buffer, buffer.Capacity, out _))
                    {
                        var deviceId = buffer.ToString();
                        if (deviceId.Contains("USB", StringComparison.OrdinalIgnoreCase))
                        {
                            devices.Add(deviceId);
                        }
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enumerating USB devices");
        }

        return devices;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // P/Invoke Declarations
    // ═══════════════════════════════════════════════════════════════════════

    private static readonly IntPtr INVALID_HANDLE_VALUE = new(-1);

    private const int DIGCF_PRESENT = 0x02;
    private const int DIGCF_ALLCLASSES = 0x04;
    private const int DIGCF_DEVICEINTERFACE = 0x10;

    private const int DIF_PROPERTYCHANGE = 0x12;
    private const int DICS_ENABLE = 1;
    private const int DICS_DISABLE = 2;
    private const int DICS_FLAG_CONFIGSPECIFIC = 0x02;

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public int cbSize;
        public Guid ClassGuid;
        public int DevInst;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_CLASSINSTALL_HEADER
    {
        public int cbSize;
        public int InstallFunction;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_PROPCHANGE_PARAMS
    {
        public SP_CLASSINSTALL_HEADER ClassInstallHeader;
        public int StateChange;
        public int Scope;
        public int HwProfile;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(
        IntPtr classGuid,
        string enumerator,
        IntPtr hwndParent,
        int flags);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(
        ref Guid classGuid,
        IntPtr enumerator,
        IntPtr hwndParent,
        int flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(
        IntPtr deviceInfoSet,
        int memberIndex,
        ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiSetClassInstallParams(
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        ref SP_PROPCHANGE_PARAMS classInstallParams,
        int classInstallParamsSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiCallClassInstaller(
        int installFunction,
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInstanceId(
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        StringBuilder deviceInstanceId,
        int deviceInstanceIdSize,
        out int requiredSize);
}
