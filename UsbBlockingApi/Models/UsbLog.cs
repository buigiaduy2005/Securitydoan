// ═══════════════════════════════════════════════════════════════════════════
// USB LOG ENTITY - Server side
// Models/UsbLog.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace UsbBlockingApi.Models;

public class UsbLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [BsonElement("SerialNumber")]
    [JsonPropertyName("serialNumber")]
    public string SerialNumber { get; set; } = string.Empty;

    [BsonElement("DeviceName")]
    [JsonPropertyName("deviceName")]
    public string DeviceName { get; set; } = string.Empty;

    [BsonElement("EventType")]
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = string.Empty;

    [BsonElement("MachineName")]
    [JsonPropertyName("machineName")]
    public string MachineName { get; set; } = string.Empty;

    [BsonElement("UserName")]
    [JsonPropertyName("userName")]
    public string UserName { get; set; } = string.Empty;

    [BsonElement("Timestamp")]
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [BsonElement("Notes")]
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [BsonElement("AgentId")]
    [JsonPropertyName("agentId")]
    public string? AgentId { get; set; }
}
