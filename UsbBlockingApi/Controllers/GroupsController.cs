// ═══════════════════════════════════════════════════════════════════════════
// GROUPS CONTROLLER - API quản lý nhóm thiết bị
// Controllers/GroupsController.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UsbBlockingApi.Models;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly MongoDbService _db;
    private readonly ILogger<GroupsController> _logger;

    public GroupsController(MongoDbService db, ILogger<GroupsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Lấy danh sách nhóm
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<DeviceGroup>>> GetGroups()
    {
        var groups = await _db.GetGroupsAsync();
        return Ok(groups);
    }

    /// <summary>
    /// Tạo nhóm mới
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<DeviceGroup>> CreateGroup([FromBody] CreateGroupDto dto)
    {
        var adminId = User.Identity?.Name ?? "unknown";

        var group = new DeviceGroup
        {
            Name = dto.Name,
            Description = dto.Description,
            Policy = dto.Policy,
            CreatedBy = adminId
        };

        await _db.CreateGroupAsync(group);

        _logger.LogInformation("Created group: {Name} by {Admin}", dto.Name, adminId);

        return CreatedAtAction(nameof(GetGroups), group);
    }

    /// <summary>
    /// Thêm agent vào nhóm
    /// </summary>
    [HttpPost("{groupId}/members/{agentId}")]
    public async Task<IActionResult> AddMember(string groupId, string agentId)
    {
        var success = await _db.AddAgentToGroupAsync(groupId, agentId);

        if (!success)
        {
            return NotFound(new { message = "Group not found" });
        }

        _logger.LogInformation("Added {Agent} to group {Group}", agentId, groupId);

        return Ok(new { message = "Agent added to group" });
    }
}

public class CreateGroupDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Policy { get; set; } = "BlockAll";
}
