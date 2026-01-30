using System.Collections.Concurrent;

namespace UsbBlockingApi.Services;

public class VideoRoomService
{
    // Dictionary to store active rooms: RoomCode -> RoomInfo
    private readonly ConcurrentDictionary<string, VideoRoom> _activeRooms = new();
    private readonly ILogger<VideoRoomService> _logger;

    public VideoRoomService(ILogger<VideoRoomService> logger)
    {
        _logger = logger;
    }

    public VideoRoom CreateRoom(string hostUserId, string hostName)
    {
        var code = GenerateRoomCode();
        var room = new VideoRoom
        {
            Code = code,
            HostUserId = hostUserId,
            CreatedAt = DateTime.UtcNow,
            Participants = new List<RoomParticipant>()
        };

        _activeRooms.TryAdd(code, room);
        _logger.LogInformation("Created video room {Code} by {Host}", code, hostName);
        return room;
    }

    public VideoRoom? GetRoom(string code)
    {
        _activeRooms.TryGetValue(code, out var room);
        return room;
    }

    public bool JoinRoom(string code, string userId, string userName)
    {
        if (_activeRooms.TryGetValue(code, out var room))
        {
            lock (room.Participants)
            {
                if (!room.Participants.Any(p => p.UserId == userId))
                {
                    room.Participants.Add(new RoomParticipant { UserId = userId, UserName = userName, JoinedAt = DateTime.UtcNow });
                }
            }
            return true;
        }
        return false;
    }

    public void RemoveParticipant(string userId)
    {
        foreach (var room in _activeRooms.Values)
        {
            lock (room.Participants)
            {
                var p = room.Participants.FirstOrDefault(x => x.UserId == userId);
                if (p != null)
                {
                    room.Participants.Remove(p);
                    // If room is empty or host leaves? 
                    // For now, keep room open unless logic to close it
                    if (room.Participants.Count == 0)
                    {
                        // Clean up empty rooms eventually?
                    }
                }
            }
        }
    }

    private string GenerateRoomCode()
    {
        var random = new Random();
        string code;
        do
        {
            code = random.Next(100000, 999999).ToString();
        } while (_activeRooms.ContainsKey(code));
        return code;
    }
}

public class VideoRoom
{
    public string Code { get; set; } = string.Empty;
    public string HostUserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<RoomParticipant> Participants { get; set; } = new();
}

public class RoomParticipant
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
}
