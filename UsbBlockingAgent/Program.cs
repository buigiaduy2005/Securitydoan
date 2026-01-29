using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using UsbBlockingAgent.Models;
using UsbBlockingAgent.Services;

Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║           USB BLOCKING AGENT - Enterprise Security         ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
Console.WriteLine();

// Load configuration
var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
if (!File.Exists(configPath))
{
    Console.WriteLine("[ERROR] Configuration file not found: appsettings.json");
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey();
    return;
}

var configJson = await File.ReadAllTextAsync(configPath);
var config = JsonSerializer.Deserialize<AgentConfig>(configJson);

if (config == null)
{
    Console.WriteLine("[ERROR] Failed to parse configuration");
    return;
}

var machineName = Environment.MachineName;
var ipAddress = GetLocalIPAddress();

Console.WriteLine($"[Agent] Machine Name: {machineName}");
Console.WriteLine($"[Agent] IP Address: {ipAddress}");
Console.WriteLine($"[Agent] Server URL: {config.ServerUrl}");
Console.WriteLine();

// Initialize services
var usbDetection = new UsbDetectionService();
var usbBlocking = new UsbBlockingService();
var apiClient = new ApiClientService(config.ServerUrl);
var signalR = new SignalRClientService(config.ServerUrl, machineName);
var namedPipe = new NamedPipeService();

// Track pending requests
var pendingDevices = new Dictionary<string, UsbDeviceInfo>();

// Connect to server
Console.WriteLine("[Agent] Connecting to server...");
var isConnected = await apiClient.LoginAsync(config.AgentId, config.AgentPassword, machineName, ipAddress);

if (!isConnected)
{
    Console.WriteLine("[WARNING] Could not connect to server. Running in offline mode.");
    Console.WriteLine("[WARNING] All USB devices will be blocked until server connection is restored.");
}
else
{
    // Connect SignalR for real-time commands
    try
    {
        // Get token from API client (we need to expose this or use shared token)
        await signalR.ConnectAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[WARNING] SignalR connection failed: {ex.Message}");
    }
}

// Handle commands from admin
signalR.OnCommandReceived += async (sender, command) =>
{
    Console.WriteLine($"[Agent] Received command: {command.Command}");
    
    switch (command.Command.ToUpper())
    {
        case "UNLOCK":
            if (!string.IsNullOrEmpty(command.SerialNumber))
            {
                var unlockResult = usbBlocking.UnlockDeviceBySerial(command.SerialNumber);
                if (unlockResult)
                {
                    ShowNotification($"USB được phép: Thiết bị với Serial {command.SerialNumber} đã được Admin phê duyệt.");
                    pendingDevices.Remove(command.SerialNumber);
                }
            }
            break;
            
        case "KEEP_BLOCK":
            if (!string.IsNullOrEmpty(command.SerialNumber))
            {
                ShowNotification($"USB bị từ chối: Thiết bị với Serial {command.SerialNumber} đã bị Admin từ chối.");
                
                if (command.EjectDevice && pendingDevices.TryGetValue(command.SerialNumber, out var device))
                {
                    usbBlocking.EjectDevice(device.DeviceId);
                }
                pendingDevices.Remove(command.SerialNumber);
            }
            break;
    }
};

// Define USB processing logic
async Task ProcessUsbDevice(UsbDeviceInfo device)
{
    Console.WriteLine();
    Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
    Console.WriteLine("║                    USB DEVICE DETECTED                     ║");
    Console.WriteLine("╠═══════════════════════════════════════════════════════════╣");
    Console.WriteLine($"║ Device: {device.DeviceName.PadRight(47)}║");
    Console.WriteLine($"║ Serial: {device.SerialNumber.PadRight(47)}║");
    Console.WriteLine($"║ Time:   {device.DetectedAt:yyyy-MM-dd HH:mm:ss}".PadRight(60) + "║");
    Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
    
    // Flag to track if we need to show block notification
    bool showBlockNotification = false;

    if (config.AutoBlockUnknownUsb)
    {
        // Block immediately (silently first)
        Console.WriteLine("[Agent] Blocking USB device pending approval...");
        usbBlocking.BlockDevice(device);
        device.IsBlocked = true;
        pendingDevices[device.SerialNumber] = device;
        showBlockNotification = true;
    }
    
    // Send request to server
    if (apiClient.IsAuthenticated)
    {
        var request = new CreateUsbRequestDto
        {
            DeviceId = device.DeviceId,
            SerialNumber = device.SerialNumber,
            DeviceName = device.DeviceName,
            VendorId = device.VendorId,
            ProductId = device.ProductId,
            UserId = config.AgentId,
            MachineName = machineName,
            IpAddress = ipAddress
        };
        
        var response = await apiClient.SendUsbRequestAsync(request);
        
        if (response?.Status == "ALLOWED")
        {
            Console.WriteLine("[Agent] USB is whitelisted. Unlocking...");
            usbBlocking.UnlockDeviceBySerial(device.SerialNumber);
            pendingDevices.Remove(device.SerialNumber);
            
            // Show Success Notification
            ShowNotification($"USB ĐÃ ĐƯỢC CẤP QUYỀN!\n{device.DeviceName}\nBạn có thể sử dụng thiết bị này.");
            showBlockNotification = false; // Don't show block warning
        }
        else if (response?.Status == "PENDING")
        {
            Console.WriteLine($"[Agent] Request sent. ID: {response.RequestId}");
            Console.WriteLine("[Agent] Waiting for admin approval...");
        }
    }
    else
    {
        Console.WriteLine("[Agent] Server not connected. USB will remain blocked.");
        ShowNotification($"Mất kết nối Server!\nUSB {device.DeviceName} bị chặn để đảm bảo an toàn.");
        showBlockNotification = false; // Already shown
    }

    if (showBlockNotification)
    {
         ShowNotification($"USB KHÔNG ĐƯỢC PHÉP!\n{device.DeviceName}\nĐang chờ Admin phê duyệt...");
    }
}

// Handle USB insertion
usbDetection.OnUsbInserted += async (sender, device) =>
{
    await ProcessUsbDevice(device);
};

// Handle USB removal
usbDetection.OnUsbRemoved += (sender, deviceId) =>
{
    Console.WriteLine($"[Agent] USB device removed: {deviceId}");
};

// Check for existing devices
Console.WriteLine("[Agent] Scanning for existing USB devices...");
var existingDevices = usbDetection.GetConnectedUsbStorageDevices();
Console.WriteLine($"[Agent] Found {existingDevices.Count} existing devices.");

foreach (var device in existingDevices)
{
    Console.WriteLine($"[Agent] Found existing device: {device.DeviceName}");
    await ProcessUsbDevice(device);
}

// Start monitoring
Console.WriteLine("[Agent] Starting USB monitoring...");
usbDetection.StartWatching();

Console.WriteLine();
Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
Console.WriteLine("║                   AGENT IS NOW RUNNING                     ║");
Console.WriteLine("║            Press Ctrl+C to stop the agent                  ║");
Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
Console.WriteLine();

// Handle graceful shutdown
var cts = new CancellationTokenSource();
Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

// Keep running
try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (TaskCanceledException)
{
    Console.WriteLine("\n[Agent] Shutting down...");
}

// Cleanup
usbDetection.Dispose();
apiClient.Dispose();
await signalR.DisposeAsync();

Console.WriteLine("[Agent] Agent stopped.");

// Helper functions
string GetLocalIPAddress()
{
    try
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
        socket.Connect("8.8.8.8", 65530);
        var endPoint = socket.LocalEndPoint as IPEndPoint;
        return endPoint?.Address.ToString() ?? "Unknown";
    }
    catch
    {
        return "Unknown";
    }
}

void ShowNotification(string message)
{
    Console.WriteLine();
    Console.WriteLine("┌─────────────────────────────────────────────────────────────┐");
    Console.WriteLine("│ NOTIFICATION                                                │");
    Console.WriteLine("├─────────────────────────────────────────────────────────────┤");
    foreach (var line in message.Split('\n'))
    {
        Console.WriteLine($"│ {line.PadRight(59)}│");
    }
    Console.WriteLine("└─────────────────────────────────────────────────────────────┘");
    Console.WriteLine();

    // Send to Tray App
    var title = "USB Blocking Agent";
    var type = NotificationType.Info;

    if (message.Contains("KHÔNG ĐƯỢC PHÉP") || message.Contains("từ chối"))
    {
        title = "❌ Cảnh báo Bảo mật";
        type = NotificationType.Warning;
    }
    else if (message.Contains("được phép"))
    {
        title = "✅ Chấp nhận USB";
        type = NotificationType.Success;
    }

    _ = namedPipe.SendNotificationAsync(title, message, type);
}

// Configuration class
public class AgentConfig
{
    public string ServerUrl { get; set; } = "http://localhost:5000";
    public string AgentId { get; set; } = "agent-001";
    public string AgentPassword { get; set; } = "Agent@123";
    public int CheckIntervalSeconds { get; set; } = 5;
    public bool AutoBlockUnknownUsb { get; set; } = true;
}
