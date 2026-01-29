using System.Runtime.InteropServices;
using System.Text;
using UsbBlockingAgent.Models;

namespace UsbBlockingAgent.Services;

/// <summary>
/// Service để chặn và unlock USB devices sử dụng SetupAPI
/// </summary>
public class UsbBlockingService
{
    // SetupAPI imports
    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr SetupDiGetClassDevs(
        ref Guid classGuid,
        IntPtr enumerator,
        IntPtr hwndParent,
        uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(
        IntPtr deviceInfoSet,
        uint memberIndex,
        ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool SetupDiGetDeviceInstanceId(
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        StringBuilder deviceInstanceId,
        uint deviceInstanceIdSize,
        out uint requiredSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiSetClassInstallParams(
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        ref SP_PROPCHANGE_PARAMS classInstallParams,
        uint classInstallParamsSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiCallClassInstaller(
        uint installFunction,
        IntPtr deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("cfgmgr32.dll", SetLastError = true)]
    private static extern int CM_Request_Device_Eject(
        uint dnDevInst,
        out uint pVetoType,
        StringBuilder pszVetoName,
        uint ulNameLength,
        uint ulFlags);

    [DllImport("cfgmgr32.dll", SetLastError = true)]
    private static extern int CM_Locate_DevNode(
        out uint pdnDevInst,
        string pDeviceID,
        uint ulFlags);

    // Constants
    private const uint DIGCF_PRESENT = 0x02;
    private const uint DIGCF_ALLCLASSES = 0x04;
    private const uint DIF_PROPERTYCHANGE = 0x12;
    private const uint DICS_DISABLE = 2;
    private const uint DICS_ENABLE = 1;
    private const uint DICS_FLAG_GLOBAL = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_PROPCHANGE_PARAMS
    {
        public SP_CLASSINSTALL_HEADER ClassInstallHeader;
        public uint StateChange;
        public uint Scope;
        public uint HwProfile;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_CLASSINSTALL_HEADER
    {
        public uint cbSize;
        public uint InstallFunction;
    }

    private readonly Dictionary<string, bool> _deviceStates = new();

    /// <summary>
    /// Chặn USB device bằng cách disable driver
    /// </summary>
    public bool BlockDevice(UsbDeviceInfo device)
    {
        Console.WriteLine($"[USB Blocking] Attempting to block device: {device.DeviceId}");
        
        try
        {
            var result = SetDeviceState(device.DeviceId, false);
            if (result)
            {
                _deviceStates[device.SerialNumber] = true;
                Console.WriteLine($"[USB Blocking] Device blocked successfully: {device.DeviceName}");
            }
            else
            {
                Console.WriteLine($"[USB Blocking] Failed to block device via SetupAPI, trying eject...");
                result = EjectDevice(device.DeviceId);
            }
            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Blocking] Error blocking device: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Unlock USB device bằng cách enable driver
    /// </summary>
    public bool UnlockDevice(UsbDeviceInfo device)
    {
        Console.WriteLine($"[USB Blocking] Attempting to unlock device: {device.DeviceId}");
        
        try
        {
            var result = SetDeviceState(device.DeviceId, true);
            if (result)
            {
                _deviceStates[device.SerialNumber] = false;
                Console.WriteLine($"[USB Blocking] Device unlocked successfully: {device.DeviceName}");
            }
            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Blocking] Error unlocking device: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Unlock device by serial number
    /// </summary>
    public bool UnlockDeviceBySerial(string serialNumber)
    {
        Console.WriteLine($"[USB Blocking] Attempting to unlock device by serial: {serialNumber}");
        
        // Re-enable the device if it was disabled
        _deviceStates[serialNumber] = false;
        
        // Note: To fully re-enable, the user may need to re-plug the device
        // or we need to find the device ID from the serial number
        Console.WriteLine($"[USB Blocking] Device {serialNumber} marked as unlocked. User may need to re-plug the device.");
        
        return true;
    }

    /// <summary>
    /// Eject USB device
    /// </summary>
    public bool EjectDevice(string deviceId)
    {
        Console.WriteLine($"[USB Blocking] Attempting to eject device: {deviceId}");
        
        try
        {
            // Clean up device ID for CM_Locate_DevNode
            var cleanDeviceId = deviceId.Replace("\\\\", "\\");
            
            if (CM_Locate_DevNode(out uint devInst, cleanDeviceId, 0) == 0)
            {
                var vetoName = new StringBuilder(256);
                var result = CM_Request_Device_Eject(devInst, out uint vetoType, vetoName, 256, 0);
                
                if (result == 0)
                {
                    Console.WriteLine($"[USB Blocking] Device ejected successfully");
                    return true;
                }
                else
                {
                    Console.WriteLine($"[USB Blocking] Failed to eject, veto type: {vetoType}, reason: {vetoName}");
                }
            }
            else
            {
                Console.WriteLine($"[USB Blocking] Could not locate device node");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[USB Blocking] Error ejecting device: {ex.Message}");
        }
        
        return false;
    }

    private bool SetDeviceState(string deviceId, bool enable)
    {
        var emptyGuid = Guid.Empty;
        var deviceInfoSet = SetupDiGetClassDevs(ref emptyGuid, IntPtr.Zero, IntPtr.Zero, 
            DIGCF_PRESENT | DIGCF_ALLCLASSES);

        if (deviceInfoSet == IntPtr.Zero || deviceInfoSet == new IntPtr(-1))
        {
            Console.WriteLine("[USB Blocking] Failed to get device info set");
            return false;
        }

        try
        {
            var deviceInfoData = new SP_DEVINFO_DATA();
            deviceInfoData.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));

            uint index = 0;
            while (SetupDiEnumDeviceInfo(deviceInfoSet, index, ref deviceInfoData))
            {
                var instanceId = new StringBuilder(256);
                if (SetupDiGetDeviceInstanceId(deviceInfoSet, ref deviceInfoData, instanceId, 256, out _))
                {
                    if (instanceId.ToString().Contains(deviceId, StringComparison.OrdinalIgnoreCase))
                    {
                        var propchangeParams = new SP_PROPCHANGE_PARAMS();
                        propchangeParams.ClassInstallHeader.cbSize = (uint)Marshal.SizeOf(typeof(SP_CLASSINSTALL_HEADER));
                        propchangeParams.ClassInstallHeader.InstallFunction = DIF_PROPERTYCHANGE;
                        propchangeParams.StateChange = enable ? DICS_ENABLE : DICS_DISABLE;
                        propchangeParams.Scope = DICS_FLAG_GLOBAL;
                        propchangeParams.HwProfile = 0;

                        if (SetupDiSetClassInstallParams(deviceInfoSet, ref deviceInfoData, 
                            ref propchangeParams, (uint)Marshal.SizeOf(typeof(SP_PROPCHANGE_PARAMS))))
                        {
                            if (SetupDiCallClassInstaller(DIF_PROPERTYCHANGE, deviceInfoSet, ref deviceInfoData))
                            {
                                Console.WriteLine($"[USB Blocking] Device state changed successfully: {(enable ? "Enabled" : "Disabled")}");
                                return true;
                            }
                        }
                        
                        Console.WriteLine($"[USB Blocking] Failed to change device state. Error: {Marshal.GetLastWin32Error()}");
                    }
                }
                index++;
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        return false;
    }

    public bool IsDeviceBlocked(string serialNumber)
    {
        return _deviceStates.TryGetValue(serialNumber, out var blocked) && blocked;
    }
}
