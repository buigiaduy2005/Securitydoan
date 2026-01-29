// ═══════════════════════════════════════════════════════════════════════════
// SIGNALR CLIENT - Nhận lệnh real-time từ Server
// Infrastructure/Network/SignalRClient.cs
// 
// Kết nối 2 chiều để nhận lệnh Unlock/Block từ Admin ngay lập tức
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Interfaces;

namespace UsbBlockingService.Infrastructure.Network;

public class SignalRClient : ISignalRClient
{
    private readonly ILogger<SignalRClient> _logger;
    private readonly string _hubUrl;
    private HubConnection? _connection;
    private readonly string _machineName;

    public bool IsConnected => _connection?.State == HubConnectionState.Connected;
    public event EventHandler<AdminCommand>? OnCommandReceived;

    public SignalRClient(ILogger<SignalRClient> logger, string baseUrl, string machineName)
    {
        _logger = logger;
        _hubUrl = $"{baseUrl.TrimEnd('/')}/hubs/usb";
        _machineName = machineName;
    }

    /// <summary>
    /// Kết nối đến SignalR Hub
    /// </summary>
    public async Task ConnectAsync(string token)
    {
        try
        {
            _connection = new HubConnectionBuilder()
                .WithUrl(_hubUrl, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                })
                .WithAutomaticReconnect(new[] { 
                    TimeSpan.Zero, 
                    TimeSpan.FromSeconds(2), 
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromSeconds(10),
                    TimeSpan.FromSeconds(30)
                })
                .Build();

            // Đăng ký handlers
            RegisterHandlers();

            // Xử lý reconnect
            _connection.Reconnecting += error =>
            {
                _logger.LogWarning("SignalR reconnecting... {Error}", error?.Message);
                return Task.CompletedTask;
            };

            _connection.Reconnected += connectionId =>
            {
                _logger.LogInformation("✓ SignalR reconnected: {ConnectionId}", connectionId);
                _ = JoinAgentGroupAsync();
                return Task.CompletedTask;
            };

            _connection.Closed += error =>
            {
                _logger.LogWarning("SignalR connection closed: {Error}", error?.Message);
                return Task.CompletedTask;
            };

            await _connection.StartAsync();
            await JoinAgentGroupAsync();
            
            _logger.LogInformation("✓ SignalR connected to {Url}", _hubUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to connect to SignalR Hub");
            throw;
        }
    }

    /// <summary>
    /// Tham gia group để nhận lệnh từ Admin
    /// </summary>
    private async Task JoinAgentGroupAsync()
    {
        if (_connection?.State == HubConnectionState.Connected)
        {
            await _connection.SendAsync("JoinAgentGroup", _machineName);
            _logger.LogDebug("Joined agent group: {MachineName}", _machineName);
        }
    }

    /// <summary>
    /// Đăng ký các handlers cho lệnh từ server
    /// </summary>
    private void RegisterHandlers()
    {
        if (_connection == null) return;

        // Nhận lệnh UNLOCK (Admin approve)
        _connection.On<string, string?>("UnlockDevice", (serialNumber, message) =>
        {
            _logger.LogInformation("Received UNLOCK command for {Serial}", serialNumber);
            OnCommandReceived?.Invoke(this, new AdminCommand
            {
                Command = "UNLOCK",
                SerialNumber = serialNumber,
                Message = message
            });
        });

        // Nhận lệnh BLOCK (Admin reject)
        _connection.On<string, bool, string?>("BlockDevice", (serialNumber, eject, message) =>
        {
            _logger.LogInformation("Received BLOCK command for {Serial}", serialNumber);
            OnCommandReceived?.Invoke(this, new AdminCommand
            {
                Command = "BLOCK",
                SerialNumber = serialNumber,
                EjectDevice = eject,
                Message = message
            });
        });

        // Nhận lệnh REVOKE (Admin thu hồi quyền)
        _connection.On<string>("RevokeDevice", (serialNumber) =>
        {
            _logger.LogInformation("Received REVOKE command for {Serial}", serialNumber);
            OnCommandReceived?.Invoke(this, new AdminCommand
            {
                Command = "REVOKE",
                SerialNumber = serialNumber
            });
        });

        // Nhận lệnh SYNC (Đồng bộ whitelist)
        _connection.On("SyncWhitelist", () =>
        {
            _logger.LogInformation("Received SYNC command");
            OnCommandReceived?.Invoke(this, new AdminCommand
            {
                Command = "SYNC"
            });
        });
    }

    /// <summary>
    /// Ngắt kết nối
    /// </summary>
    public async Task DisconnectAsync()
    {
        if (_connection != null)
        {
            await _connection.StopAsync();
            _logger.LogInformation("SignalR disconnected");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
        {
            await _connection.DisposeAsync();
        }
    }
}
