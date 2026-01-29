// ═══════════════════════════════════════════════════════════════════════════
// SIGNALR HUB - Real-time communication
// Hubs/UsbHub.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace UsbBlockingApi.Hubs;

[Authorize]
public class UsbHub : Hub
{
    private readonly ILogger<UsbHub> _logger;

    public UsbHub(ILogger<UsbHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var user = Context.User?.Identity?.Name ?? "Unknown";
        var role = Context.User?.IsInRole("Admin") == true ? "Admin" : "Agent";

        if (role == "Admin")
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            _logger.LogInformation("Admin connected: {User}", user);
        }
        else
        {
            // Agent joins với tên máy
            await Groups.AddToGroupAsync(Context.ConnectionId, "Agents");
            _logger.LogInformation("Agent connected: {User}", user);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var user = Context.User?.Identity?.Name ?? "Unknown";
        _logger.LogInformation("Client disconnected: {User}", user);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Agent join group theo MachineName để nhận lệnh riêng
    /// </summary>
    public async Task JoinAgentGroup(string machineName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, machineName);
        _logger.LogDebug("Agent joined group: {MachineName}", machineName);
    }

    /// <summary>
    /// Admin gửi lệnh UNLOCK đến Agent cụ thể
    /// </summary>
    public async Task UnlockDevice(string machineName, string serialNumber, string? message)
    {
        await Clients.Group(machineName).SendAsync("UnlockDevice", serialNumber, message);
        _logger.LogInformation("Sent UnlockDevice to {Machine} for {Serial}", machineName, serialNumber);
    }

    /// <summary>
    /// Admin gửi lệnh BLOCK đến Agent cụ thể
    /// </summary>
    public async Task BlockDevice(string machineName, string serialNumber, bool eject, string? message)
    {
        await Clients.Group(machineName).SendAsync("BlockDevice", serialNumber, eject, message);
        _logger.LogInformation("Sent BlockDevice to {Machine} for {Serial}", machineName, serialNumber);
    }

    /// <summary>
    /// Admin thu hồi quyền USB
    /// </summary>
    public async Task RevokeDevice(string serialNumber)
    {
        await Clients.Group("Agents").SendAsync("RevokeDevice", serialNumber);
        _logger.LogInformation("Sent RevokeDevice for {Serial} to all agents", serialNumber);
    }

    /// <summary>
    /// Yêu cầu tất cả agents đồng bộ whitelist
    /// </summary>
    public async Task SyncWhitelist()
    {
        await Clients.Group("Agents").SendAsync("SyncWhitelist");
        _logger.LogInformation("Sent SyncWhitelist to all agents");
    }
}
