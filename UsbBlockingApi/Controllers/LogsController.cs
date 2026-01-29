// ═══════════════════════════════════════════════════════════════════════════
// LOGS CONTROLLER - API xem lịch sử logs
// Controllers/LogsController.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UsbBlockingApi.Models;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LogsController : ControllerBase
{
    private readonly MongoDbService _db;
    private readonly ILogger<LogsController> _logger;

    public LogsController(MongoDbService db, ILogger<LogsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Lấy danh sách logs
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<UsbLog>>> GetLogs(
        [FromQuery] int limit = 100,
        [FromQuery] string? serialNumber = null)
    {
        var logs = await _db.GetLogsAsync(limit, serialNumber);
        return Ok(logs);
    }

    /// <summary>
    /// Agent gửi logs lên server (batch sync)
    /// </summary>
    [HttpPost("sync")]
    [AllowAnonymous]
    public async Task<IActionResult> SyncLogs([FromBody] List<UsbLog> logs)
    {
        foreach (var log in logs)
        {
            await _db.LogEventAsync(log);
        }

        _logger.LogInformation("Synced {Count} logs from agent", logs.Count);
        return Ok(new { synced = logs.Count });
    }

    /// <summary>
    /// Thống kê logs theo loại sự kiện
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<LogStats>> GetStats()
    {
        var logs = await _db.GetLogsAsync(1000);

        var stats = new LogStats
        {
            TotalEvents = logs.Count,
            BlockedCount = logs.Count(l => l.EventType == "Blocked"),
            AllowedCount = logs.Count(l => l.EventType == "Allowed"),
            ApprovedCount = logs.Count(l => l.EventType == "Approved"),
            RejectedCount = logs.Count(l => l.EventType == "Rejected"),
            RevokedCount = logs.Count(l => l.EventType == "Revoked"),
            UniqueDevices = logs.Select(l => l.SerialNumber).Distinct().Count(),
            UniqueMachines = logs.Select(l => l.MachineName).Distinct().Count()
        };

        return Ok(stats);
    }
}

public class LogStats
{
    public int TotalEvents { get; set; }
    public int BlockedCount { get; set; }
    public int AllowedCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public int RevokedCount { get; set; }
    public int UniqueDevices { get; set; }
    public int UniqueMachines { get; set; }
}
