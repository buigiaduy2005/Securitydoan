using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Driver;
using UsbBlockingApi.Hubs;
using UsbBlockingApi.Models;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsbController : ControllerBase
{
    private readonly MongoDbService _mongoDb;
    private readonly IHubContext<UsbNotificationHub> _hubContext;
    private readonly ILogger<UsbController> _logger;

    public UsbController(
        MongoDbService mongoDb, 
        IHubContext<UsbNotificationHub> hubContext,
        ILogger<UsbController> logger)
    {
        _mongoDb = mongoDb;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Agent gửi request khi phát hiện USB
    /// </summary>
    [HttpPost("request")]
    [Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> CreateRequest([FromBody] CreateUsbRequestDto dto)
    {
        // Kiểm tra whitelist trước
        var isWhitelisted = await _mongoDb.Whitelist
            .Find(w => w.UserId == dto.UserId && w.SerialNumber == dto.SerialNumber && w.IsActive)
            .AnyAsync();

        if (isWhitelisted)
        {
            _logger.LogInformation("USB {SerialNumber} is whitelisted for user {UserId}", dto.SerialNumber, dto.UserId);
            
            // Log action
            await _mongoDb.AuditLogs.InsertOneAsync(new AuditLog
            {
                Action = "USB_ALLOWED_WHITELIST",
                Details = $"USB {dto.DeviceName} ({dto.SerialNumber}) allowed via whitelist",
                UserId = dto.UserId,
                MachineName = dto.MachineName
            });

            return Ok(new { Status = "ALLOWED", Message = "USB is whitelisted" });
        }

        // Tạo request mới
        var request = new UsbRequest
        {
            DeviceId = dto.DeviceId,
            SerialNumber = dto.SerialNumber,
            DeviceName = dto.DeviceName,
            VendorId = dto.VendorId,
            ProductId = dto.ProductId,
            UserId = dto.UserId,
            MachineName = dto.MachineName,
            IpAddress = dto.IpAddress,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _mongoDb.UsbRequests.InsertOneAsync(request);

        // Log action
        await _mongoDb.AuditLogs.InsertOneAsync(new AuditLog
        {
            Action = "USB_DETECTED",
            Details = $"USB {dto.DeviceName} ({dto.SerialNumber}) detected and blocked pending approval",
            UserId = dto.UserId,
            MachineName = dto.MachineName,
            RelatedRequestId = request.Id
        });

        // Notify admins via SignalR
        await _hubContext.Clients.Group("admins").SendAsync("OnUsbRequestReceived", new
        {
            request.Id,
            request.DeviceId,
            request.SerialNumber,
            request.DeviceName,
            request.UserId,
            request.MachineName,
            request.CreatedAt,
            Status = "Pending"
        });

        _logger.LogInformation("USB request created: {Id} for {SerialNumber} from {MachineName}", 
            request.Id, dto.SerialNumber, dto.MachineName);

        return Ok(new { Status = "PENDING", RequestId = request.Id, Message = "Request created, waiting for admin approval" });
    }

    /// <summary>
    /// Lấy danh sách pending requests (cho Admin)
    /// </summary>
    [HttpGet("requests")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetRequests([FromQuery] string? status = null)
    {
        var filter = Builders<UsbRequest>.Filter.Empty;
        
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<RequestStatus>(status, true, out var requestStatus))
        {
            filter = Builders<UsbRequest>.Filter.Eq(r => r.Status, requestStatus);
        }

        var requests = await _mongoDb.UsbRequests
            .Find(filter)
            .SortByDescending(r => r.CreatedAt)
            .Limit(100)
            .ToListAsync();

        return Ok(requests);
    }

    /// <summary>
    /// Lấy chi tiết một request
    /// </summary>
    [HttpGet("requests/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetRequest(string id)
    {
        var request = await _mongoDb.UsbRequests.Find(r => r.Id == id).FirstOrDefaultAsync();
        if (request == null)
            return NotFound();

        return Ok(request);
    }

    /// <summary>
    /// Admin approve request - cho phép USB
    /// </summary>
    [HttpPut("approve/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ApproveRequest(string id, [FromBody] ApproveRequestDto dto)
    {
        var request = await _mongoDb.UsbRequests.Find(r => r.Id == id).FirstOrDefaultAsync();
        if (request == null)
            return NotFound();

        if (request.Status != RequestStatus.Pending)
            return BadRequest("Request already processed");

        var adminUsername = User.Identity?.Name ?? "Unknown";

        // Update request status
        await _mongoDb.UsbRequests.UpdateOneAsync(
            r => r.Id == id,
            Builders<UsbRequest>.Update
                .Set(r => r.Status, RequestStatus.Approved)
                .Set(r => r.ProcessedAt, DateTime.UtcNow)
                .Set(r => r.ProcessedBy, adminUsername)
                .Set(r => r.Notes, dto.Notes));

        // Add to whitelist if requested
        if (dto.AddToWhitelist)
        {
            await _mongoDb.Whitelist.InsertOneAsync(new WhitelistEntry
            {
                UserId = request.UserId,
                SerialNumber = request.SerialNumber,
                DeviceName = request.DeviceName,
                AddedAt = DateTime.UtcNow,
                AddedBy = adminUsername,
                IsActive = true
            });
        }

        // Log action
        await _mongoDb.AuditLogs.InsertOneAsync(new AuditLog
        {
            Action = "APPROVED",
            Details = $"USB {request.DeviceName} ({request.SerialNumber}) approved" + 
                      (dto.AddToWhitelist ? " and added to whitelist" : ""),
            UserId = request.UserId,
            MachineName = request.MachineName,
            PerformedBy = adminUsername,
            RelatedRequestId = id
        });

        // Send UNLOCK command to agent via SignalR
        await _hubContext.Clients.Group($"agent_{request.MachineName}").SendAsync("OnCommandReceived", new
        {
            Command = "UNLOCK",
            RequestId = id,
            SerialNumber = request.SerialNumber
        });

        _logger.LogInformation("Request {Id} approved by {Admin}", id, adminUsername);

        return Ok(new { Message = "Request approved", Command = "UNLOCK" });
    }

    /// <summary>
    /// Admin reject request - giữ chặn USB
    /// </summary>
    [HttpPut("reject/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RejectRequest(string id, [FromBody] RejectRequestDto dto)
    {
        var request = await _mongoDb.UsbRequests.Find(r => r.Id == id).FirstOrDefaultAsync();
        if (request == null)
            return NotFound();

        if (request.Status != RequestStatus.Pending)
            return BadRequest("Request already processed");

        var adminUsername = User.Identity?.Name ?? "Unknown";

        // Update request status
        await _mongoDb.UsbRequests.UpdateOneAsync(
            r => r.Id == id,
            Builders<UsbRequest>.Update
                .Set(r => r.Status, RequestStatus.Rejected)
                .Set(r => r.ProcessedAt, DateTime.UtcNow)
                .Set(r => r.ProcessedBy, adminUsername)
                .Set(r => r.Notes, dto.Reason));

        // Log action
        await _mongoDb.AuditLogs.InsertOneAsync(new AuditLog
        {
            Action = "REJECTED",
            Details = $"USB {request.DeviceName} ({request.SerialNumber}) rejected. Reason: {dto.Reason}",
            UserId = request.UserId,
            MachineName = request.MachineName,
            PerformedBy = adminUsername,
            RelatedRequestId = id
        });

        // Send KEEP_BLOCK command to agent via SignalR
        await _hubContext.Clients.Group($"agent_{request.MachineName}").SendAsync("OnCommandReceived", new
        {
            Command = "KEEP_BLOCK",
            RequestId = id,
            SerialNumber = request.SerialNumber,
            EjectDevice = dto.EjectDevice
        });

        _logger.LogInformation("Request {Id} rejected by {Admin}", id, adminUsername);

        return Ok(new { Message = "Request rejected", Command = "KEEP_BLOCK" });
    }

    /// <summary>
    /// Lấy whitelist của user cụ thể
    /// </summary>
    [HttpGet("whitelist/{userId}")]
    [Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> GetWhitelist(string userId)
    {
        var whitelist = await _mongoDb.Whitelist
            .Find(w => w.UserId == userId && w.IsActive)
            .ToListAsync();

        return Ok(whitelist);
    }

    /// <summary>
    /// Thêm USB vào whitelist (Admin)
    /// </summary>
    [HttpPost("whitelist")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddToWhitelist([FromBody] AddWhitelistDto dto)
    {
        var adminUsername = User.Identity?.Name ?? "Unknown";

        var entry = new WhitelistEntry
        {
            UserId = dto.UserId,
            SerialNumber = dto.SerialNumber,
            DeviceName = dto.DeviceName,
            AddedAt = DateTime.UtcNow,
            AddedBy = adminUsername,
            IsActive = true
        };

        await _mongoDb.Whitelist.InsertOneAsync(entry);

        await _mongoDb.AuditLogs.InsertOneAsync(new AuditLog
        {
            Action = "WHITELIST_ADDED",
            Details = $"USB {dto.DeviceName} ({dto.SerialNumber}) added to whitelist for user {dto.UserId}",
            UserId = dto.UserId,
            PerformedBy = adminUsername
        });

        return Ok(entry);
    }

    /// <summary>
    /// Xóa USB khỏi whitelist (Admin)
    /// </summary>
    [HttpDelete("whitelist/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveFromWhitelist(string id)
    {
        var adminUsername = User.Identity?.Name ?? "Unknown";

        var entry = await _mongoDb.Whitelist.Find(w => w.Id == id).FirstOrDefaultAsync();
        if (entry == null)
            return NotFound();

        await _mongoDb.Whitelist.UpdateOneAsync(
            w => w.Id == id,
            Builders<WhitelistEntry>.Update.Set(w => w.IsActive, false));

        await _mongoDb.AuditLogs.InsertOneAsync(new AuditLog
        {
            Action = "WHITELIST_REMOVED",
            Details = $"USB {entry.DeviceName} ({entry.SerialNumber}) removed from whitelist",
            UserId = entry.UserId,
            PerformedBy = adminUsername
        });

        return Ok(new { Message = "Removed from whitelist" });
    }

    /// <summary>
    /// Lấy audit logs (Admin)
    /// </summary>
    [HttpGet("logs")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetLogs([FromQuery] int limit = 100)
    {
        var logs = await _mongoDb.AuditLogs
            .Find(_ => true)
            .SortByDescending(l => l.Timestamp)
            .Limit(limit)
            .ToListAsync();

        return Ok(logs);
    }
}

// DTOs
public record CreateUsbRequestDto(
    string DeviceId,
    string SerialNumber,
    string DeviceName,
    string? VendorId,
    string? ProductId,
    string UserId,
    string MachineName,
    string? IpAddress
);

public record ApproveRequestDto(
    bool AddToWhitelist = false,
    string? Notes = null
);

public record RejectRequestDto(
    string? Reason = null,
    bool EjectDevice = true
);

public record AddWhitelistDto(
    string UserId,
    string SerialNumber,
    string DeviceName
);
