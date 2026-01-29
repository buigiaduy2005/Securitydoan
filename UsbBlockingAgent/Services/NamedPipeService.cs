using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using UsbBlockingAgent.Models;

namespace UsbBlockingAgent.Services;

public class NamedPipeService
{
    private readonly string _pipeName = "UsbBlockingServicePipe";

    public async Task SendNotificationAsync(string title, string message, NotificationType type = NotificationType.Info)
    {
        try
        {
            await using var pipe = new NamedPipeClientStream(
                ".",
                _pipeName,
                PipeDirection.Out,
                PipeOptions.Asynchronous);

            // Connect to Tray App (Timeout 1s - fail fast if UI not running)
            await pipe.ConnectAsync(1000);

            var notification = new NotificationMessage
            {
                Title = title,
                Message = message,
                Type = type,
                DurationMs = 5000
            };

            var json = JsonSerializer.Serialize(notification);
            var buffer = Encoding.UTF8.GetBytes(json);
            await pipe.WriteAsync(buffer, 0, buffer.Length);
            
            // Allow time for receiver to read before closing
            // (Though ReadToEndAsync usually waits for close, a small flush helps)
            await pipe.FlushAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NamedPipe] Error sending notification: {ex.Message}");
        }
    }
}

public class NotificationMessage
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public int DurationMs { get; set; } = 5000;
}

public enum NotificationType
{
    Info,
    Warning,
    Error,
    Success
}
