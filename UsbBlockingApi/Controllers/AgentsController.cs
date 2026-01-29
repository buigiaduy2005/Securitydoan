// ═══════════════════════════════════════════════════════════════════════════
// AGENTS CONTROLLER - API quản lý Agents
// Controllers/AgentsController.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UsbBlockingApi.Models;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AgentsController : ControllerBase
{
    private readonly MongoDbService _db;
    private readonly ILogger<AgentsController> _logger;

    public AgentsController(MongoDbService db, ILogger<AgentsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Lấy danh sách tất cả agents
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Agent>>> GetAgents()
    {
        var agents = await _db.GetAllAgentsAsync();
        return Ok(agents);
    }

    /// <summary>
    /// Lấy thông tin một agent
    /// </summary>
    [HttpGet("{agentId}")]
    public async Task<ActionResult<Agent>> GetAgent(string agentId)
    {
        var agent = await _db.GetAgentAsync(agentId);
        if (agent == null)
        {
            return NotFound();
        }
        return Ok(agent);
    }

    /// <summary>
    /// Đăng ký agent mới hoặc cập nhật agent hiện có
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<Agent>> RegisterAgent([FromBody] RegisterAgentDto dto)
    {
        var agent = new Agent
        {
            AgentId = dto.AgentId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            MachineName = dto.MachineName,
            IpAddress = dto.IpAddress,
            OsVersion = dto.OsVersion,
            AgentVersion = dto.AgentVersion,
            Status = "Online"
        };

        var result = await _db.RegisterAgentAsync(agent);

        _logger.LogInformation("Agent registered: {AgentId} ({MachineName})", 
            dto.AgentId, dto.MachineName);

        return Ok(result);
    }

    /// <summary>
    /// Vô hiệu hóa agent
    /// </summary>
    [HttpPost("{agentId}/disable")]
    public async Task<IActionResult> DisableAgent(string agentId)
    {
        var agent = await _db.GetAgentAsync(agentId);
        if (agent == null)
        {
            return NotFound();
        }

        await _db.UpdateAgentStatusAsync(agentId, "Disabled");

        _logger.LogInformation("Agent disabled: {AgentId}", agentId);

        return Ok(new { message = "Agent disabled" });
    }
}

public class RegisterAgentDto
{
    public string AgentId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? OsVersion { get; set; }
    public string? AgentVersion { get; set; }
}
