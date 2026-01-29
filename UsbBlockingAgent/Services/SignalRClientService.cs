using Microsoft.AspNetCore.SignalR.Client;
using UsbBlockingAgent.Models;

namespace UsbBlockingAgent.Services;

/// <summary>
/// SignalR Client để nhận real-time commands từ server
/// </summary>
public class SignalRClientService : IAsyncDisposable
{
    private HubConnection? _connection;
    private readonly string _hubUrl;
    private readonly string _machineName;
    private string? _token;

    public event EventHandler<CommandMessage>? OnCommandReceived;
    public event EventHandler? OnConnected;
    public event EventHandler? OnDisconnected;

    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public SignalRClientService(string serverUrl, string machineName)
    {
        _hubUrl = $"{serverUrl.TrimEnd('/')}/hubs/usb-notification";
        _machineName = machineName;
    }

    public void SetToken(string token)
    {
        _token = token;
    }

    public async Task ConnectAsync()
    {
        Console.WriteLine($"[SignalR] Connecting to hub: {_hubUrl}...");

        _connection = new HubConnectionBuilder()
            .WithUrl(_hubUrl, options =>
            {
                if (!string.IsNullOrEmpty(_token))
                {
                    options.AccessTokenProvider = () => Task.FromResult(_token);
                }
            })
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30) })
            .Build();

        // Handle incoming commands from admin
        _connection.On<CommandMessage>("OnCommandReceived", command =>
        {
            Console.WriteLine($"[SignalR] Command received: {command.Command} for request {command.RequestId}");
            OnCommandReceived?.Invoke(this, command);
        });

        _connection.Reconnecting += error =>
        {
            Console.WriteLine($"[SignalR] Connection lost. Reconnecting...");
            return Task.CompletedTask;
        };

        _connection.Reconnected += connectionId =>
        {
            Console.WriteLine($"[SignalR] Reconnected with ID: {connectionId}");
            _ = JoinAgentGroupAsync();
            return Task.CompletedTask;
        };

        _connection.Closed += error =>
        {
            Console.WriteLine($"[SignalR] Connection closed. {error?.Message}");
            OnDisconnected?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        };

        try
        {
            await _connection.StartAsync();
            Console.WriteLine($"[SignalR] Connected successfully. Connection ID: {_connection.ConnectionId}");
            
            await JoinAgentGroupAsync();
            OnConnected?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SignalR] Connection failed: {ex.Message}");
            throw;
        }
    }

    private async Task JoinAgentGroupAsync()
    {
        if (_connection?.State == HubConnectionState.Connected)
        {
            await _connection.InvokeAsync("JoinAgentGroup", _machineName);
            Console.WriteLine($"[SignalR] Joined agent group: agent_{_machineName}");
        }
    }

    public async Task DisconnectAsync()
    {
        if (_connection != null)
        {
            await _connection.StopAsync();
            Console.WriteLine("[SignalR] Disconnected");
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
