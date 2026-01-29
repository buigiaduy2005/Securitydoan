// ═══════════════════════════════════════════════════════════════════════════
// WHITELIST CONTROLLER - API quản lý Whitelist
// Controllers/WhitelistController.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using UsbBlockingApi.Hubs;
using UsbBlockingApi.Models;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WhitelistController : ControllerBase
{
    private readonly MongoDbService _db;
    private readonly IHubContext<UsbHub> _hubContext;
    private readonly ILogger<WhitelistController> _logger;

    public WhitelistController(
        MongoDbService db,
        IHubContext<UsbHub> hubContext,
        ILogger<WhitelistController> logger)
    {
        _db = db;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Lấy danh sách whitelist
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<WhitelistEntry>>> GetWhitelist()
    {
        var whitelist = await _db.GetWhitelistAsync();
        return Ok(whitelist);
    }

    /// <summary>
    /// Thêm USB vào whitelist
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<WhitelistEntry>> AddToWhitelist([FromBody] AddWhitelistRequest request)
    {
        var adminId = User.Identity?.Name ?? "unknown";

        var entry = new WhitelistEntry
        {
            SerialNumber = request.SerialNumber,
            DeviceName = request.DeviceName,
            VendorId = request.VendorId,
            ProductId = request.ProductId,
            ApprovedBy = adminId,
            ApprovedAt = DateTime.UtcNow,
            ExpiresAt = request.ExpiresInHours.HasValue 
                ? DateTime.UtcNow.AddHours(request.ExpiresInHours.Value) 
                : null,
            Notes = request.Notes,
            IsGlobal = request.IsGlobal,
            AllowedAgents = request.AllowedAgents
        };

        await _db.AddToWhitelistAsync(entry);

        // Log event
        await _db.LogEventAsync(new UsbLog
        {
            SerialNumber = entry.SerialNumber,
            DeviceName = entry.DeviceName,
            EventType = "WhitelistAdded",
            Notes = $"Added by {adminId}"
        });

        // Thông báo tất cả agents sync whitelist
        await _hubContext.Clients.Group("Agents").SendAsync("SyncWhitelist");

        _logger.LogInformation("Added to whitelist: {Serial} by {Admin}", request.SerialNumber, adminId);

        return CreatedAtAction(nameof(GetWhitelist), entry);
    }

    /// <summary>
    /// Thu hồi quyền USB (Revoke)
    /// </summary>
    [HttpDelete("{serialNumber}")]
    public async Task<IActionResult> RevokeWhitelist(string serialNumber)
    {
        var adminId = User.Identity?.Name ?? "unknown";

        var success = await _db.RevokeWhitelistAsync(serialNumber, adminId);

        if (!success)
        {
            return NotFound(new { message = "Serial not found in whitelist" });
        }

        // Log event
        await _db.LogEventAsync(new UsbLog
        {
            SerialNumber = serialNumber,
            EventType = "Revoked",
            Notes = $"Revoked by {adminId}"
        });

        // Thông báo tất cả agents
        await _hubContext.Clients.Group("Agents").SendAsync("RevokeDevice", serialNumber);

        _logger.LogInformation("Revoked whitelist: {Serial} by {Admin}", serialNumber, adminId);

        return Ok(new { message = "USB access revoked successfully" });
    }

    /// <summary>
    /// Kiểm tra Serial có trong whitelist không (cho Agent gọi)
    /// </summary>
    [HttpGet("check/{serialNumber}")]
    [AllowAnonymous]
    public async Task<ActionResult<WhitelistCheckResponse>> CheckWhitelist(string serialNumber)
    {
        var entry = await _db.GetWhitelistEntryAsync(serialNumber);

        if (entry == null)
        {
            return Ok(new WhitelistCheckResponse { IsAllowed = false });
        }

        // Kiểm tra hết hạn
        if (entry.ExpiresAt.HasValue && entry.ExpiresAt < DateTime.UtcNow)
        {
            return Ok(new WhitelistCheckResponse { IsAllowed = false, Reason = "Expired" });
        }

        return Ok(new WhitelistCheckResponse
        {
            IsAllowed = true,
            DeviceName = entry.DeviceName,
            ApprovedBy = entry.ApprovedBy,
            ExpiresAt = entry.ExpiresAt
        });
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DTOs
// ═══════════════════════════════════════════════════════════════════════════

public class AddWhitelistRequest
{
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string? VendorId { get; set; }
    public string? ProductId { get; set; }
    public int? ExpiresInHours { get; set; }
    public string? Notes { get; set; }
    public bool IsGlobal { get; set; } = true;
    public List<string>? AllowedAgents { get; set; }
}

public class WhitelistCheckResponse
{
    public bool IsAllowed { get; set; }
    public string? Reason { get; set; }
    public string? DeviceName { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
