// ═══════════════════════════════════════════════════════════════════════════
// NAMED PIPE CLIENT - Nhận thông báo từ Service
// Services/NamedPipeClient.cs
// ═══════════════════════════════════════════════════════════════════════════

using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace UsbTrayApp.Services;

public class NamedPipeClient
{
    private readonly string _pipeName = "UsbBlockingServicePipe";
    private CancellationTokenSource? _cts;
    private bool _isRunning;

    public event EventHandler<NotificationMessage>? OnNotificationReceived;

    public async Task StartAsync()
    {
        _isRunning = true;
        _cts = new CancellationTokenSource();

        Console.WriteLine("Starting Notification Listener (Pipe Server)...");

        while (_isRunning && !_cts.Token.IsCancellationRequested)
        {
            try
            {
                // Create Server Stream (Listen for Agent)
                await using var pipe = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.In, 
                    1, 
                    PipeTransmissionMode.Byte, 
                    PipeOptions.Asynchronous);

                // Wait for Agent to connect
                await pipe.WaitForConnectionAsync(_cts.Token);

                // Read message
                using var reader = new StreamReader(pipe, Encoding.UTF8);
                var json = await reader.ReadToEndAsync(_cts.Token);

                if (!string.IsNullOrEmpty(json))
                {
                    var message = JsonSerializer.Deserialize<NotificationMessage>(json);
                    if (message != null)
                    {
                        OnNotificationReceived?.Invoke(this, message);
                    }
                }
                
                // Disconnect is handled by Dispose (end of using)
                if (pipe.IsConnected) pipe.Disconnect();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Pipe Error: {ex.Message}");
                await Task.Delay(1000, _cts.Token);
            }
        }
    }

    public void Stop()
    {
        _isRunning = false;
        _cts?.Cancel();
    }
}
