using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using UsbBlockingApi.Models;

namespace UsbBlockingApi.Services;

public class AuthService
{
    private readonly MongoDbService _mongoDb;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(MongoDbService mongoDb, IConfiguration configuration, ILogger<AuthService> logger)
    {
        _mongoDb = mongoDb;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string?> LoginAsync(string username, string password)
    {
        var user = await _mongoDb.Users
            .Find(u => u.Username == username && u.IsActive)
            .FirstOrDefaultAsync();

        if (user == null || !VerifyPassword(password, user.PasswordHash))
        {
            _logger.LogWarning("Login failed for user: {Username}", username);
            return null;
        }

        // Update last seen
        await _mongoDb.Users.UpdateOneAsync(
            u => u.Id == user.Id,
            Builders<User>.Update.Set(u => u.LastSeen, DateTime.UtcNow));

        return GenerateJwtToken(user);
    }

    public async Task<User?> RegisterAsync(string username, string password, string role = "User")
    {
        // Check if user exists
        var existingUser = await _mongoDb.Users
            .Find(u => u.Username == username)
            .FirstOrDefaultAsync();

        if (existingUser != null)
        {
            _logger.LogWarning("User already exists: {Username}", username);
            return null;
        }

        var user = new User
        {
            Username = username,
            PasswordHash = HashPassword(password),
            Role = role,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _mongoDb.Users.InsertOneAsync(user);
        _logger.LogInformation("User registered: {Username} with role {Role}", username, role);
        return user;
    }

    public async Task<User?> RegisterAgentAsync(string agentId, string password, string machineName, string? ipAddress)
    {
        var existingUser = await _mongoDb.Users
            .Find(u => u.Username == agentId)
            .FirstOrDefaultAsync();

        if (existingUser != null)
        {
            // Update existing agent
            await _mongoDb.Users.UpdateOneAsync(
                u => u.Id == existingUser.Id,
                Builders<User>.Update
                    .Set(u => u.MachineName, machineName)
                    .Set(u => u.IpAddress, ipAddress)
                    .Set(u => u.LastSeen, DateTime.UtcNow));
            return existingUser;
        }

        var agent = new User
        {
            Username = agentId,
            PasswordHash = HashPassword(password),
            Role = "Agent",
            MachineName = machineName,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _mongoDb.Users.InsertOneAsync(agent);
        _logger.LogInformation("Agent registered: {AgentId} on {MachineName}", agentId, machineName);
        return agent;
    }

    private string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id!),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("machineName", user.MachineName ?? "")
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(_configuration["Jwt:ExpireMinutes"]!)),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }

    private static bool VerifyPassword(string password, string hash)
    {
        return HashPassword(password) == hash;
    }
}
