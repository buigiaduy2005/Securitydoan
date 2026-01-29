// ═══════════════════════════════════════════════════════════════════════════
// DEVICE GROUP ENTITY - Server side
// Models/DeviceGroup.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UsbBlockingApi.Models;

public class DeviceGroup
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    /// <summary>
    /// Policy: BlockAll, AllowAll, WhitelistOnly, AllowWithLogging
    /// </summary>
    public string Policy { get; set; } = "BlockAll";
    
    /// <summary>
    /// Danh sách AgentId/MachineName trong nhóm
    /// </summary>
    public List<string> Members { get; set; } = new();
    
    /// <summary>
    /// Whitelist riêng cho nhóm này (Serial Numbers)
    /// </summary>
    public List<string> GroupWhitelist { get; set; } = new();
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
}
