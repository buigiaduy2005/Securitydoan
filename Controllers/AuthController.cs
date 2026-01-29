using Microsoft.AspNetCore.Mvc;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Login cho Admin hoặc Agent
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var token = await _authService.LoginAsync(dto.Username, dto.Password);
        if (token == null)
            return Unauthorized(new { Message = "Invalid username or password" });

        return Ok(new { Token = token });
    }

    /// <summary>
    /// Register Admin account (chỉ dùng cho setup ban đầu)
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var user = await _authService.RegisterAsync(dto.Username, dto.Password, dto.Role ?? "Admin");
        if (user == null)
            return BadRequest(new { Message = "User already exists" });

        return Ok(new { Message = "User registered successfully", UserId = user.Id });
    }

    /// <summary>
    /// Register Agent - được gọi bởi Agent khi khởi động
    /// </summary>
    [HttpPost("register-agent")]
    public async Task<IActionResult> RegisterAgent([FromBody] RegisterAgentDto dto)
    {
        var agent = await _authService.RegisterAgentAsync(
            dto.AgentId, 
            dto.Password, 
            dto.MachineName, 
            dto.IpAddress);

        if (agent == null)
            return BadRequest(new { Message = "Failed to register agent" });

        var token = await _authService.LoginAsync(dto.AgentId, dto.Password);
        return Ok(new { Token = token, AgentId = agent.Id });
    }
}

public record LoginDto(string Username, string Password);
public record RegisterDto(string Username, string Password, string? Role);
public record RegisterAgentDto(string AgentId, string Password, string MachineName, string? IpAddress);
