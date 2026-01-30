using Microsoft.AspNetCore.Mvc;
using UsbBlockingApi.Services;

namespace UsbBlockingApi.Controllers;

[ApiController]
[Route("api/video")]
public class VideoController : ControllerBase
{
    private readonly VideoRoomService _videoService;
    private readonly ChatService _chatService;

    public VideoController(VideoRoomService videoService, ChatService chatService)
    {
        _videoService = videoService;
        _chatService = chatService;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequest request)
    {
        var user = await _chatService.GetUserByIdAsync(request.HostUserId);
        if (user == null) return BadRequest("Invalid Host User ID");

        var room = _videoService.CreateRoom(user.Id!, user.FullName!);
        return Ok(room);
    }

    [HttpPost("join")]
    public async Task<IActionResult> JoinRoom([FromBody] JoinRoomRequest request)
    {
        var user = await _chatService.GetUserByIdAsync(request.UserId);
        if (user == null) return BadRequest("Invalid User ID");

        var success = _videoService.JoinRoom(request.RoomCode, user.Id!, user.FullName!);
        if (!success) return NotFound("Room not found");

        var room = _videoService.GetRoom(request.RoomCode);
        return Ok(room);
    }
}

public class CreateRoomRequest
{
    public string HostUserId { get; set; } = string.Empty;
}

public class JoinRoomRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
}
