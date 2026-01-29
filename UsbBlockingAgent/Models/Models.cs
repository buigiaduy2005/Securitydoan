namespace UsbBlockingAgent.Models;

public class UsbDeviceInfo
{
    public string DeviceId { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string? VendorId { get; set; }
    public string? ProductId { get; set; }
    public string? DriveLetters { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.Now;
    public bool IsBlocked { get; set; } = false;
}

public class CreateUsbRequestDto
{
    public string DeviceId { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string? VendorId { get; set; }
    public string? ProductId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
}

public class CommandMessage
{
    public string Command { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public bool EjectDevice { get; set; } = false;
}

public class ApiResponse
{
    public string Status { get; set; } = string.Empty;
    public string? RequestId { get; set; }
    public string? Message { get; set; }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string? AgentId { get; set; }
}
