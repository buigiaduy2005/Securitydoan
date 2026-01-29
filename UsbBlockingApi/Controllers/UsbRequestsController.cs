// ═══════════════════════════════════════════════════════════════════════════
// USB REQUESTS CONTROLLER - API xử lý yêu cầu USB
// Controllers/UsbRequestsController.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using UsbBlockingApi.Hubs;
using UsbBlockingApi.Models;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/usb")]
public class UsbRequestsController : ControllerBase
{
    private readonly MongoDbService _db;
    private readonly IHubContext<UsbHub> _hubContext;
    private readonly ILogger<UsbRequestsController> _logger;

    public UsbRequestsController(
        MongoDbService db,
        IHubContext<UsbHub> hubContext,
        ILogger<UsbRequestsController> logger)
    {
        _db = db;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Agent gửi yêu cầu cấp quyền USB
    /// </summary>
    [HttpPost("request")]
    public async Task<ActionResult<UsbRequestResponse>> CreateRequest([FromBody] CreateUsbRequest request)
    {
        // Kiểm tra whitelist trước
        var whitelisted = await _db.GetWhitelistEntryAsync(request.SerialNumber);
        if (whitelisted != null)
        {
            // Kiểm tra hết hạn
            if (!whitelisted.ExpiresAt.HasValue || whitelisted.ExpiresAt > DateTime.UtcNow)
            {
                // Log accepted event
                await _db.LogEventAsync(new UsbLog
                {
                    SerialNumber = request.SerialNumber,
                    DeviceName = request.DeviceName,
                    EventType = "Allowed",
                    MachineName = request.MachineName,
                    UserName = request.UserName ?? "",
                    AgentId = request.AgentId,
                    Notes = "Auto-allowed from Whitelist"
                });

                return Ok(new UsbRequestResponse
                {
                    RequestId = "N/A",
                    Status = "ALLOWED",
                    Message = "USB is whitelisted"
                });
            }
        }

        // Tạo request mới
        var usbRequest = new UsbRequest
        {
            SerialNumber = request.SerialNumber,
            DeviceName = request.DeviceName,
            VendorId = request.VendorId,
            ProductId = request.ProductId,
            AgentId = request.AgentId ?? "unknown",
            MachineName = request.MachineName,
            IpAddress = request.IpAddress,
            UserName = request.UserName,
            Status = "Pending"
        };

        await _db.CreateRequestAsync(usbRequest);

        // Log event
        await _db.LogEventAsync(new UsbLog
        {
            SerialNumber = request.SerialNumber,
            DeviceName = request.DeviceName,
            EventType = "Blocked",
            MachineName = request.MachineName,
            UserName = request.UserName ?? "",
            AgentId = request.AgentId
        });

        // Thông báo Admin Dashboard
        await _hubContext.Clients.Group("Admins").SendAsync("NewUsbRequest", new
        {
            usbRequest.Id,
            usbRequest.SerialNumber,
            usbRequest.DeviceName,
            usbRequest.MachineName,
            usbRequest.RequestedAt
        });

        _logger.LogInformation("New USB request: {Serial} from {Machine}", 
            request.SerialNumber, request.MachineName);

        return Ok(new UsbRequestResponse
        {
            RequestId = usbRequest.Id ?? "",
            Status = "PENDING",
            Message = "Request sent to admin"
        });
    }

    /// <summary>
    /// Lấy danh sách requests đang chờ
    /// </summary>
    [HttpGet("requests/pending")]
    [Authorize]
    public async Task<ActionResult<List<UsbRequest>>> GetPendingRequests()
    {
        var requests = await _db.GetPendingRequestsAsync();
        return Ok(requests);
    }

    /// <summary>
    /// Admin phê duyệt request
    /// </summary>
    [HttpPost("requests/{requestId}/approve")]
    [Authorize]
    public async Task<IActionResult> ApproveRequest(string requestId, [FromBody] ApproveRequestDto dto)
    {
        var adminId = User.Identity?.Name ?? "unknown";
        var request = await _db.GetRequestByIdAsync(requestId);

        if (request == null)
        {
            return NotFound(new { message = "Request not found" });
        }

        // Cập nhật request
        await _db.ApproveRequestAsync(requestId, adminId, dto.DurationHours);

        // Thêm vào whitelist
        var entry = new WhitelistEntry
        {
            SerialNumber = request.SerialNumber,
            DeviceName = request.DeviceName,
            VendorId = request.VendorId,
            ProductId = request.ProductId,
            ApprovedBy = adminId,
            ApprovedAt = DateTime.UtcNow,
            ExpiresAt = dto.DurationHours.HasValue 
                ? DateTime.UtcNow.AddHours(dto.DurationHours.Value) 
                : null,
            Notes = dto.Notes
        };

        await _db.AddToWhitelistAsync(entry);

        // Log event
        await _db.LogEventAsync(new UsbLog
        {
            SerialNumber = request.SerialNumber,
            DeviceName = request.DeviceName,
            EventType = "Approved",
            MachineName = request.MachineName,
            Notes = $"Approved by {adminId}"
        });

        // Gửi lệnh UNLOCK về Agent
        await _hubContext.Clients.Group(request.MachineName).SendAsync(
            "UnlockDevice",
            request.SerialNumber,
            dto.Message ?? "USB đã được Admin phê duyệt");

        _logger.LogInformation("Approved USB: {Serial} by {Admin}", request.SerialNumber, adminId);

        return Ok(new { message = "USB approved successfully" });
    }

    /// <summary>
    /// Admin từ chối request
    /// </summary>
    [HttpPost("requests/{requestId}/reject")]
    [Authorize]
    public async Task<IActionResult> RejectRequest(string requestId, [FromBody] RejectRequestDto dto)
    {
        var adminId = User.Identity?.Name ?? "unknown";
        var request = await _db.GetRequestByIdAsync(requestId);

        if (request == null)
        {
            return NotFound(new { message = "Request not found" });
        }

        // Cập nhật request
        await _db.RejectRequestAsync(requestId, adminId, dto.Reason);

        // Log event
        await _db.LogEventAsync(new UsbLog
        {
            SerialNumber = request.SerialNumber,
            DeviceName = request.DeviceName,
            EventType = "Rejected",
            MachineName = request.MachineName,
            Notes = $"Rejected by {adminId}: {dto.Reason}"
        });

        // Gửi lệnh BLOCK về Agent (eject nếu cần)
        await _hubContext.Clients.Group(request.MachineName).SendAsync(
            "BlockDevice",
            request.SerialNumber,
            dto.EjectDevice,
            dto.Message ?? "USB đã bị Admin từ chối");

        _logger.LogInformation("Rejected USB: {Serial} by {Admin}", request.SerialNumber, adminId);

        return Ok(new { message = "USB rejected" });
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DTOs
// ═══════════════════════════════════════════════════════════════════════════

public class CreateUsbRequest
{
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string? VendorId { get; set; }
    public string? ProductId { get; set; }
    public string? AgentId { get; set; }
    public string MachineName { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserName { get; set; }
}

public class UsbRequestResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
}

public class ApproveRequestDto
{
    public int? DurationHours { get; set; }
    public string? Message { get; set; }
    public string? Notes { get; set; }
}

public class RejectRequestDto
{
    public string? Reason { get; set; }
    public string? Message { get; set; }
    public bool EjectDevice { get; set; } = true;
}
