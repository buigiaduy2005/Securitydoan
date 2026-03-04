// ═══════════════════════════════════════════════════════════════════════════
// CHAT CONTROLLER - REST API for Chat operations
// Controllers/ChatController.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UsbBlockingApi.Services;
using UsbBlockingApi.Models;
using UsbBlockingApi.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly ChatService _chatService;
    private readonly ILogger<ChatController> _logger;
    private readonly IConfiguration _config;
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatController(ChatService chatService, ILogger<ChatController> logger, IConfiguration config, IHubContext<ChatHub> hubContext)
    {
        _chatService = chatService;
        _logger = logger;
        _config = config;
        _hubContext = hubContext;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // USER ENDPOINTS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Register a new chat user
    /// </summary>
    [HttpPost("users/register")]
    public async Task<IActionResult> RegisterUser([FromBody] RegisterUserDto dto)
    {
        try
        {
            var user = await _chatService.RegisterUserAsync(
                dto.Username, 
                dto.Password, 
                dto.FullName, 
                dto.LinkedAgentId,
                dto.Role ?? "Employee");

            return Ok(new
            {
                message = "User registered successfully",
                userId = user.Id,
                username = user.Username,
                linkedAgentId = user.LinkedAgentId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering user");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Authenticate user (for chat login)
    /// </summary>
    [HttpPost("users/face-register")]
    public async Task<IActionResult> RegisterFace([FromBody] FaceRegisterDto dto)
    {
        try
        {
            await _chatService.RegisterFaceAsync(dto.UserId, dto.FaceDescriptor);
            return Ok(new { message = "FaceID registered successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("users/face-login")]
    public async Task<IActionResult> LoginWithFace([FromBody] FaceLoginDto dto)
    {
        try
        {
            var user = await _chatService.AuthenticateFaceAsync(dto.FaceDescriptor);
            if (user == null)
            {
                return Unauthorized(new { error = "Face not recognized" });
            }

            var token = GenerateJwtToken(user.Id!, user.Role ?? "Employee");

            return Ok(new
            {
                token,
                userId = user.Id,
                username = user.Username,
                fullName = user.FullName,
                role = user.Role
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Authenticate user (for chat login)
    /// </summary>
    [HttpPost("users/authenticate")]
    public async Task<IActionResult> Authenticate([FromBody] LoginDto dto)
    {
        try
        {
            var user = await _chatService.AuthenticateAsync(dto.Username, dto.Password);
            if (user == null)
            {
                return Unauthorized(new { error = "Invalid credentials" });
            }

            // Note: You may want to generate a JWT token here
            // For now, just return user info
            var token = GenerateJwtToken(user.Id!, user.Role ?? "Employee");

            return Ok(new
            {
                token,
                userId = user.Id,
                username = user.Username,
                fullName = user.FullName,
                role = user.Role
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error authenticating user");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get all users
    /// </summary>
    [HttpGet("users")]
    public async Task<IActionResult> GetAllUsers()
    {
        try
        {
            var users = await _chatService.GetAllUsersAsync();
            var result = users.Select(u => new
            {
                u.Id,
                u.Username,
                u.FullName,
                u.Role,
                u.IsOnline,
                u.LastSeen,
                u.LinkedAgentId,
                u.FaceDescriptor,
                u.PublicKey
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get user by ID
    /// </summary>
    [HttpGet("users/{userId}")]
    public async Task<IActionResult> GetUserById(string userId)
    {
        try
        {
            var user = await _chatService.GetUserByIdAsync(userId);
            if (user == null) return NotFound(new { error = "User not found" });

            return Ok(new
            {
                user.Id,
                user.Username,
                user.FullName,
                user.Role,
                user.IsOnline,
                user.LastSeen,
                user.LinkedAgentId,
                user.PublicKey
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Update user info (Role, FullName, LinkedAgent)
    /// </summary>
    [HttpPut("users/{userId}")]
    public async Task<IActionResult> UpdateUser(string userId, [FromBody] UpdateUserRequest request)
    {
        try
        {
            await _chatService.UpdateUserAsync(userId, request.FullName, request.Role, request.LinkedAgentId, request.PublicKey);
            return Ok(new { message = "User updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Delete user
    /// </summary>
    [HttpDelete("users/{userId}")]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        try
        {
            await _chatService.DeleteUserAsync(userId);
            return Ok(new { message = "User deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user");
            return BadRequest(new { error = ex.Message });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // CONVERSATION ENDPOINTS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Create a new conversation
    /// </summary>
    [HttpPost("conversations")]
    public async Task<IActionResult> CreateConversation([FromBody] CreateConversationDto dto)
    {
        try
        {
            var conversation = await _chatService.CreateConversationAsync(
                dto.ParticipantIds, 
                dto.Type ?? "Direct", 
                dto.Name);

            return Ok(conversation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating conversation");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get user's conversations
    /// </summary>
    [HttpGet("conversations/user/{userId}")]
    public async Task<IActionResult> GetUserConversations(string userId)
    {
        try
        {
            var conversations = await _chatService.GetUserConversationsAsync(userId);
            return Ok(conversations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting conversations");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get conversation details
    /// </summary>
    [HttpGet("conversations/{conversationId}")]
    public async Task<IActionResult> GetConversation(string conversationId)
    {
        try
        {
            var conversation = await _chatService.GetConversationAsync(conversationId);
            if (conversation == null)
            {
                return NotFound();
            }
            return Ok(conversation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting conversation");
            return BadRequest(new { error = ex.Message });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MESSAGE ENDPOINTS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Get conversation messages (history)
    /// </summary>
    [HttpGet("conversations/{conversationId}/messages")]
    public async Task<IActionResult> GetMessages(string conversationId, [FromQuery] int limit = 50)
    {
        try
        {
            var messages = await _chatService.GetConversationMessagesAsync(conversationId, limit);
            return Ok(messages);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // FEED ENDPOINTS
    // ═══════════════════════════════════════════════════════════════════════

    // FEED ENDPOINTS
    // ═══════════════════════════════════════════════════════════════════════════

    [HttpPost("upload")]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file uploaded" });

        try
        {
            // Ensure uploads directory exists
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsDir))
                Directory.CreateDirectory(uploadsDir);

            // Generate unique filename
            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Return relative URL
            // Assumes client can access http://host:port/uploads/filename
            var fileUrl = $"/uploads/{fileName}";
            return Ok(new { url = fileUrl });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("posts")]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
    {
        _logger.LogInformation("CreatePost initiated. Content: {Content}", request.Content);
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            _logger.LogInformation("CreatePost: UserId from token: {UserId}, Role: {Role}", userId, role);

            if (userId == null) 
            {
                _logger.LogWarning("CreatePost: UserId is null");
                return Unauthorized();
            }

            // Test if User ID is valid ObjectId
            if (!MongoDB.Bson.ObjectId.TryParse(userId, out _))
            {
                 _logger.LogWarning("CreatePost: UserId '{UserId}' is NOT a valid ObjectId", userId);
            }

            // Attempt to find user in Chat DB
            ChatUser? user = null;
            try 
            {
                user = await _chatService.GetUserByIdAsync(userId);
                _logger.LogInformation("CreatePost: GetUserByIdAsync returned: {User}", user == null ? "null" : user.Username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreatePost: Error in GetUserByIdAsync");
                // Don't throw, try fallback
            }
            
            if (user != null)
            {
                 _logger.LogInformation("CreatePost: User found in Chat DB. Creating standard post.");
                 var post = await _chatService.CreatePostAsync(userId, request.Content, request.ImageUrl);
                 return Ok(post);
            }
            else
            {
                _logger.LogInformation("CreatePost: User NOT found in Chat DB. Checking claims.");
                if (role == "Admin")
                {
                    _logger.LogInformation("CreatePost: User is Admin. Creating System Post.");
                    var post = await _chatService.CreateSystemPostAsync(userId, request.Content, request.ImageUrl);
                    return Ok(post);
                }
                
                _logger.LogWarning("CreatePost: User not found and not Admin. Unauthorized.");
                return Unauthorized();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CreatePost CRITICAL Error");
            return BadRequest(new { error = ex.Message, stack = ex.StackTrace, source = ex.Source });
        }
    }

    [HttpGet("posts")]
    public async Task<IActionResult> GetPosts([FromQuery] int limit = 50)
    {
        try
        {
            var posts = await _chatService.GetPostsAsync(limit);
            return Ok(posts);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("posts/{postId}")]
    [Authorize(Roles = "Admin")] // Ensure only admins can delete posts
    public async Task<IActionResult> DeletePost(string postId)
    {
        try
        {
            await _chatService.DeletePostAsync(postId);
            return Ok(new { message = "Post deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting post {PostId}", postId);
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Send a message (REST alternative to SignalR)
    /// </summary>
    [HttpPost("messages/send")]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageDto dto)
    {
        try
        {
            var users = await _chatService.GetAllUsersAsync();
            var sender = users.FirstOrDefault(u => u.Id == dto.SenderId);
            if (sender == null) return BadRequest(new { error = "Sender not found" });

            var message = await _chatService.SendMessageAsync(
                dto.SenderId, 
                dto.ConversationId, 
                dto.Content, 
                dto.Type ?? "Text");

            // Broadcast via SignalR
            await _hubContext.Clients.Group($"conversation_{dto.ConversationId}").SendAsync("ReceiveMessage", new
            {
                MessageId = message.Id,
                ConversationId = message.ConversationId,
                SenderId = message.SenderId,
                SenderName = sender.FullName,
                Content = message.Content,
                Timestamp = message.Timestamp
            });

            return Ok(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // AUDIT LOGS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Get audit logs
    /// </summary>
    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int limit = 100)
    {
        try
        {
            var logs = await _chatService.GetAuditLogsAsync(limit);
            return Ok(logs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit logs");
            return BadRequest(new { error = ex.Message });
        }
    }
    private string GenerateJwtToken(string userId, string role)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "SuperSecretKey12345678901234567890"));
        
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId), // SignalR uses NameIdentifier as Context.UserIdentifier
            new Claim(ClaimTypes.Name, userId),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "UsbBlockingApi",
            audience: _config["Jwt:Audience"] ?? "UsbBlockingClients",
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DTOs
// ═══════════════════════════════════════════════════════════════════════════

public class RegisterUserDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? LinkedAgentId { get; set; }
    public string? Role { get; set; }
}

public class UpdateUserRequest
{
    public string? FullName { get; set; }
    public string? Role { get; set; }
    public string? LinkedAgentId { get; set; }
    public string? PublicKey { get; set; }
}

public class LoginDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class CreateConversationDto
{
    public List<string> ParticipantIds { get; set; } = new();
    public string? Type { get; set; }
    public string? Name { get; set; }
}

public class SendMessageDto
{
    public string SenderId { get; set; } = string.Empty;
    public string ConversationId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Type { get; set; }
}

public class FaceRegisterDto
{
    public string UserId { get; set; } = string.Empty;
    public string FaceDescriptor { get; set; } = string.Empty;
}

public class FaceLoginDto
{
    public string FaceDescriptor { get; set; } = string.Empty;
}

public class CreatePostRequest
{
    public string Content { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}
