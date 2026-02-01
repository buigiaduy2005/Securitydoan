// ═══════════════════════════════════════════════════════════════════════════
// AUTH CONTROLLER - Xác thực Login
// Controllers/AuthController.cs
// ═══════════════════════════════════════════════════════════════════════════

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using UsbBlockingApi.Services;
using Microsoft.AspNetCore.Authorization;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly MongoDbService _db;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IConfiguration config, 
        MongoDbService db,
        ILogger<AuthController> logger)
    {
        _config = config;
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Admin Login
    /// </summary>
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        // Get admin password from config, default to "Admin@123" if not set
        var adminPassword = _config["AdminPassword"] ?? "Admin@123";

        // Check if password matches
        if (request.Password != adminPassword)
        {
            return Unauthorized(new { message = "Mật khẩu không đúng" });
        }

        // Generate token for admin user
        var token = GenerateJwtToken(request.Username ?? "admin", "Admin");

        _logger.LogInformation("Admin logged in: {Username}", request.Username ?? "admin");

        return Ok(new LoginResponse
        {
            Token = token,
            Username = request.Username ?? "admin",
            Role = "Admin",
            ExpiresIn = 86400 // 24 hours
        });
    }

    /// <summary>
    /// Agent Login
    /// </summary>
    [HttpPost("agent/login")]
    public async Task<IActionResult> AgentLogin([FromBody] AgentLoginRequest request)
    {
        var agent = await _db.GetAgentAsync(request.AgentId);

        if (agent == null)
        {
            // Tự động đăng ký agent mới
            agent = new Models.Agent
            {
                AgentId = request.AgentId,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                MachineName = request.MachineName,
                IpAddress = request.IpAddress,
                Status = "Online"
            };
            await _db.RegisterAgentAsync(agent);
        }
        else
        {
            // Verify password
            if (!BCrypt.Net.BCrypt.Verify(request.Password, agent.PasswordHash))
            {
                return Unauthorized(new { message = "Invalid credentials" });
            }

            // Update status
            await _db.UpdateAgentStatusAsync(request.AgentId, "Online");
        }

        var token = GenerateJwtToken(request.AgentId, "Agent");

        _logger.LogInformation("Agent logged in: {AgentId} ({MachineName})", 
            request.AgentId, request.MachineName);

        return Ok(new LoginResponse
        {
            Token = token,
            Username = request.AgentId,
            Role = "Agent",
            ExpiresIn = 604800 // 7 days
        });
    }

    /// <summary>
    /// Renew Token (Keep Alive)
    /// </summary>
    [HttpPost("renew")]
    [Authorize] // Requires valid existing token
    public IActionResult Renew()
    {
        var username = User.Identity?.Name;
        var role = User.FindFirst(ClaimTypes.Role)?.Value;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(role))
        {
            return Unauthorized();
        }

        var token = GenerateJwtToken(username, role);
        return Ok(new { token });
    }

    private string GenerateJwtToken(string username, string role)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "SuperSecretKey12345678901234567890"));
        
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, username), // REQUIRED for SignalR Context.UserIdentifier
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Get expiry from config, default to 60 minutes if not set
        if (!int.TryParse(_config["Jwt:ExpireMinutes"], out int expireMinutes))
        {
            expireMinutes = 60;
        }

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "UsbBlockingApi",
            audience: _config["Jwt:Audience"] ?? "UsbBlockingClients",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DTOs
// ═══════════════════════════════════════════════════════════════════════════

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AgentLoginRequest
{
    public string AgentId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}
