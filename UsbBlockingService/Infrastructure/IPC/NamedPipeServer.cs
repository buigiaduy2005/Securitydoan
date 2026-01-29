// ═══════════════════════════════════════════════════════════════════════════
// NAMED PIPE SERVER - Giao tiếp Service <-> Tray App
// Infrastructure/IPC/NamedPipeServer.cs
// 
// Service (SYSTEM) không thể hiển thị UI trên Desktop
// Dùng Named Pipes để gửi lệnh sang Tray App (chạy ở User Session)
// ═══════════════════════════════════════════════════════════════════════════

using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Interfaces;

namespace UsbBlockingService.Infrastructure.IPC;

public class NamedPipeServer : INotificationSender
{
    private readonly ILogger<NamedPipeServer> _logger;
    private readonly string _pipeName = "UsbBlockingServicePipe";
    private CancellationTokenSource? _cts;
    private Task? _serverTask;
    private readonly List<NamedPipeServerStream> _connectedClients = new();
    private readonly object _clientLock = new();

    public NamedPipeServer(ILogger<NamedPipeServer> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Bắt đầu lắng nghe kết nối từ Tray App
    /// </summary>
    public Task StartAsync()
    {
        _cts = new CancellationTokenSource();
        _serverTask = Task.Run(() => ListenForClientsAsync(_cts.Token));
        _logger.LogInformation("✓ Named Pipe Server started on: {PipeName}", _pipeName);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Dừng server
    /// </summary>
    public async Task StopAsync()
    {
        _cts?.Cancel();
        
        lock (_clientLock)
        {
            foreach (var client in _connectedClients)
            {
                try { client.Dispose(); } catch { }
            }
            _connectedClients.Clear();
        }

        if (_serverTask != null)
        {
            await _serverTask;
        }

        _logger.LogInformation("Named Pipe Server stopped");
    }

    /// <summary>
    /// Lắng nghe và chấp nhận kết nối từ Tray App
    /// </summary>
    private async Task ListenForClientsAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                // Tạo pipe mới để chờ client
                var pipe = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.Out,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Message,
                    PipeOptions.Asynchronous);

                _logger.LogDebug("Waiting for Tray App to connect...");
                
                await pipe.WaitForConnectionAsync(ct);
                
                lock (_clientLock)
                {
                    _connectedClients.Add(pipe);
                }

                _logger.LogInformation("✓ Tray App connected! Total clients: {Count}", _connectedClients.Count);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in pipe listener");
                await Task.Delay(1000, ct); // Đợi 1s rồi thử lại
            }
        }
    }

    /// <summary>
    /// Gửi thông báo đến tất cả Tray App đang kết nối
    /// </summary>
    public async Task SendNotificationAsync(NotificationMessage message)
    {
        var json = JsonSerializer.Serialize(message);
        var bytes = Encoding.UTF8.GetBytes(json);

        List<NamedPipeServerStream> disconnectedClients = new();

        lock (_clientLock)
        {
            foreach (var client in _connectedClients)
            {
                try
                {
                    if (client.IsConnected)
                    {
                        client.Write(bytes, 0, bytes.Length);
                        client.Flush();
                        _logger.LogDebug("Sent notification to Tray App: {Title}", message.Title);
                    }
                    else
                    {
                        disconnectedClients.Add(client);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send to client, removing");
                    disconnectedClients.Add(client);
                }
            }

            // Xóa các client đã disconnect
            foreach (var client in disconnectedClients)
            {
                _connectedClients.Remove(client);
                try { client.Dispose(); } catch { }
            }
        }

        if (_connectedClients.Count == 0)
        {
            _logger.LogWarning("No Tray App clients connected - Notification not delivered");
        }

        await Task.CompletedTask;
    }
}
