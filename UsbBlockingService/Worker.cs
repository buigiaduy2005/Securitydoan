// ═══════════════════════════════════════════════════════════════════════════
// USB BLOCKING WORKER - Windows Service Entry Point
// Worker.cs
// 
// Background Worker chạy như Windows Service
// Khởi tạo và điều phối các services
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.Extensions.Options;
using UsbBlockingService.Application.Services;
using UsbBlockingService.Core.Interfaces;
using UsbBlockingService.Infrastructure.Network;

namespace UsbBlockingService;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly AppSettings _settings;

    private UsbManagementService? _usbManagement;
    private IApiClient? _apiClient;
    private ISignalRClient? _signalRClient;

    public Worker(
        ILogger<Worker> logger,
        IServiceProvider serviceProvider,
        IOptions<AppSettings> settings)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("╔════════════════════════════════════════════════════════════╗");
        _logger.LogInformation("║       USB BLOCKING SERVICE - Enterprise Security          ║");
        _logger.LogInformation("║             Starting Windows Service...                   ║");
        _logger.LogInformation("╚════════════════════════════════════════════════════════════╝");

        try
        {
            using var scope = _serviceProvider.CreateScope();

            // Lấy các services từ DI container
            _apiClient = scope.ServiceProvider.GetRequiredService<IApiClient>();
            _signalRClient = scope.ServiceProvider.GetRequiredService<ISignalRClient>();
            _usbManagement = scope.ServiceProvider.GetRequiredService<UsbManagementService>();

            // Step 1: Đăng nhập vào Server
            await ConnectToServerAsync();

            // Step 2: Khởi động USB Management
            await _usbManagement.StartAsync();

            // Step 3: Đồng bộ whitelist từ server
            if (_apiClient.IsConnected)
            {
                await _usbManagement.SyncWhitelistFromServerAsync();
            }

            _logger.LogInformation("═══════════════════════════════════════════════════════════");
            _logger.LogInformation("  SERVICE IS NOW RUNNING");
            _logger.LogInformation("  Machine: {Machine}", Environment.MachineName);
            _logger.LogInformation("  Server: {Server}", _settings.ServerUrl);
            _logger.LogInformation("═══════════════════════════════════════════════════════════");

            // Giữ service chạy
            while (!stoppingToken.IsCancellationRequested)
            {
                // Periodic health check
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                
                // Reconnect nếu mất kết nối
                if (!_apiClient.IsConnected)
                {
                    _logger.LogWarning("Server connection lost. Attempting to reconnect...");
                    await ConnectToServerAsync();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Service đang dừng
            _logger.LogInformation("Service is stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in USB Blocking Service");
            throw;
        }
        finally
        {
            if (_usbManagement != null)
            {
                await _usbManagement.StopAsync();
            }
        }
    }

    private async Task ConnectToServerAsync()
    {
        var machineName = Environment.MachineName;
        var ipAddress = GetLocalIpAddress();

        _logger.LogInformation("Connecting to server: {Url}", _settings.ServerUrl);

        var loginSuccess = await _apiClient!.LoginAsync(
            _settings.AgentId,
            _settings.AgentPassword,
            machineName,
            ipAddress);

        if (loginSuccess)
        {
            _logger.LogInformation("✓ Connected to server successfully");
            
            // Kết nối SignalR
            try
            {
                // Lấy token từ ApiClient (cần expose hoặc chia sẻ)
                await _signalRClient!.ConnectAsync(_settings.AgentId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("SignalR connection failed: {Error}", ex.Message);
            }
        }
        else
        {
            _logger.LogWarning("✗ Could not connect to server. Running in OFFLINE mode.");
            _logger.LogWarning("USB blocking will still work using local whitelist.");
        }
    }

    private string GetLocalIpAddress()
    {
        try
        {
            using var socket = new System.Net.Sockets.Socket(
                System.Net.Sockets.AddressFamily.InterNetwork,
                System.Net.Sockets.SocketType.Dgram,
                0);
            socket.Connect("8.8.8.8", 65530);
            var endPoint = socket.LocalEndPoint as System.Net.IPEndPoint;
            return endPoint?.Address.ToString() ?? "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// APP SETTINGS - Cấu hình ứng dụng
// ═══════════════════════════════════════════════════════════════════════════

public class AppSettings
{
    public string ServerUrl { get; set; } = "http://localhost:5000";
    public string AgentId { get; set; } = "agent-001";
    public string AgentPassword { get; set; } = "Agent@123";
    public bool AutoBlockUnknownUsb { get; set; } = true;
}
