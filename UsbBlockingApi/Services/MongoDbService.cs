// ═══════════════════════════════════════════════════════════════════════════
// MONGODB SERVICE - Kết nối và quản lý MongoDB
// Services/MongoDbService.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Driver;
using UsbBlockingApi.Models;

namespace UsbBlockingApi.Services;

public class MongoDbService
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MongoDbService> _logger;

    public MongoDbService(IConfiguration configuration, ILogger<MongoDbService> logger)
    {
        _logger = logger;
        
        var connectionString = configuration["MongoDB:ConnectionString"] ?? "mongodb://localhost:27017";
        var databaseName = configuration["MongoDB:DatabaseName"] ?? "UsbBlockingDb";

        try
        {
            var client = new MongoClient(connectionString);
            _database = client.GetDatabase(databaseName);
            
            // Tạo indexes
            CreateIndexes();
            
            _logger.LogInformation("✓ Connected to MongoDB: {Database}", databaseName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to MongoDB");
            throw;
        }
    }

    private void CreateIndexes()
    {
        try
        {
            // Whitelist indexes
            var whitelistCollection = GetCollection<WhitelistEntry>("whitelist");
            whitelistCollection.Indexes.CreateOne(
                new CreateIndexModel<WhitelistEntry>(
                    Builders<WhitelistEntry>.IndexKeys.Ascending(x => x.SerialNumber)));

            // USB Requests indexes
            var requestsCollection = GetCollection<UsbRequest>("usb_requests");
            requestsCollection.Indexes.CreateMany(new[]
            {
                new CreateIndexModel<UsbRequest>(
                    Builders<UsbRequest>.IndexKeys.Ascending(x => x.Status)),
                new CreateIndexModel<UsbRequest>(
                    Builders<UsbRequest>.IndexKeys.Descending(x => x.RequestedAt))
            });

            // Logs indexes
            var logsCollection = GetCollection<UsbLog>("usb_logs");
            logsCollection.Indexes.CreateMany(new[]
            {
                new CreateIndexModel<UsbLog>(
                    Builders<UsbLog>.IndexKeys.Descending(x => x.Timestamp)),
                new CreateIndexModel<UsbLog>(
                    Builders<UsbLog>.IndexKeys.Ascending(x => x.SerialNumber))
            });

            // Agents indexes
            var agentsCollection = GetCollection<Agent>("agents");
            agentsCollection.Indexes.CreateOne(
                new CreateIndexModel<Agent>(
                    Builders<Agent>.IndexKeys.Ascending(x => x.AgentId),
                    new CreateIndexOptions { Unique = true }));

            _logger.LogDebug("MongoDB indexes created");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not create some indexes");
        }
    }

    public async Task InitDatabaseAsync()
    {
        try 
        {
            // 1. Ensure Indexes (implicitly creates collections)
            CreateIndexes();

            // 2. Check if we need to seed data
            var requestCollection = GetCollection<UsbRequest>("usb_requests");
            var count = await requestCollection.CountDocumentsAsync(_ => true);

            if (count == 0)
            {
                _logger.LogInformation("Database is empty. Seeding initial data...");

                // Seed Dummy Request
                var dummyRequest = new UsbRequest
                {
                    SerialNumber = "TEST-USB-SEED-001",
                    DeviceName = "Kingston DataTraveler (Test)",
                    VendorId = "VID_0951",
                    ProductId = "PID_1666",
                    AgentId = "agent-seed",
                    MachineName = "SERVER-SEED",
                    IpAddress = "127.0.0.1",
                    UserName = "System",
                    Status = "Pending",
                    RequestedAt = DateTime.UtcNow
                };

                await requestCollection.InsertOneAsync(dummyRequest);
                _logger.LogInformation("✓ Seeded dummy USB request.");
            }

            // Seed dummy whitelist entry
            var whitelistCollection = GetCollection<WhitelistEntry>("whitelist");
            var wlCount = await whitelistCollection.CountDocumentsAsync(_ => true);
            if (wlCount == 0)
            {
                var dummyWl = new WhitelistEntry
                {
                    SerialNumber = "TEST-USB-WHITELIST-001",
                    DeviceName = "Company Secure USB",
                    Status = "Active",
                    ApprovedBy = "System",
                    ApprovedAt = DateTime.UtcNow
                };
                await whitelistCollection.InsertOneAsync(dummyWl);
                _logger.LogInformation("✓ Seeded dummy whitelist entry.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing database");
        }
    }

    public IMongoCollection<T> GetCollection<T>(string name) => _database.GetCollection<T>(name);

    // ═══════════════════════════════════════════════════════════════════════
    // WHITELIST OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<WhitelistEntry>> GetWhitelistAsync()
    {
        var collection = GetCollection<WhitelistEntry>("whitelist");
        return await collection.Find(x => x.Status == "Active").ToListAsync();
    }

    public async Task<WhitelistEntry?> GetWhitelistEntryAsync(string serialNumber)
    {
        var collection = GetCollection<WhitelistEntry>("whitelist");
        return await collection.Find(x => x.SerialNumber == serialNumber && x.Status == "Active").FirstOrDefaultAsync();
    }

    public async Task<WhitelistEntry> AddToWhitelistAsync(WhitelistEntry entry)
    {
        var collection = GetCollection<WhitelistEntry>("whitelist");
        await collection.InsertOneAsync(entry);
        return entry;
    }

    public async Task<bool> RevokeWhitelistAsync(string serialNumber, string adminId)
    {
        var collection = GetCollection<WhitelistEntry>("whitelist");
        var update = Builders<WhitelistEntry>.Update
            .Set(x => x.Status, "Revoked")
            .Set(x => x.RevokedAt, DateTime.UtcNow)
            .Set(x => x.RevokedBy, adminId);

        var result = await collection.UpdateOneAsync(
            x => x.SerialNumber == serialNumber && x.Status == "Active",
            update);

        return result.ModifiedCount > 0;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // USB REQUEST OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<UsbRequest>> GetPendingRequestsAsync()
    {
        var collection = GetCollection<UsbRequest>("usb_requests");
        return await collection
            .Find(x => x.Status == "Pending")
            .SortByDescending(x => x.RequestedAt)
            .ToListAsync();
    }

    public async Task<UsbRequest> CreateRequestAsync(UsbRequest request)
    {
        var collection = GetCollection<UsbRequest>("usb_requests");
        await collection.InsertOneAsync(request);
        return request;
    }

    public async Task<bool> ApproveRequestAsync(string requestId, string adminId, int? durationHours)
    {
        var collection = GetCollection<UsbRequest>("usb_requests");
        var update = Builders<UsbRequest>.Update
            .Set(x => x.Status, "Approved")
            .Set(x => x.ProcessedBy, adminId)
            .Set(x => x.ProcessedAt, DateTime.UtcNow)
            .Set(x => x.ApprovalDurationHours, durationHours);

        var result = await collection.UpdateOneAsync(
            x => x.Id == requestId,
            update);

        return result.ModifiedCount > 0;
    }

    public async Task<bool> RejectRequestAsync(string requestId, string adminId, string? reason)
    {
        var collection = GetCollection<UsbRequest>("usb_requests");
        var update = Builders<UsbRequest>.Update
            .Set(x => x.Status, "Rejected")
            .Set(x => x.ProcessedBy, adminId)
            .Set(x => x.ProcessedAt, DateTime.UtcNow)
            .Set(x => x.RejectReason, reason);

        var result = await collection.UpdateOneAsync(
            x => x.Id == requestId,
            update);

        return result.ModifiedCount > 0;
    }

    public async Task<UsbRequest?> GetRequestByIdAsync(string requestId)
    {
        var collection = GetCollection<UsbRequest>("usb_requests");
        return await collection.Find(x => x.Id == requestId).FirstOrDefaultAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // LOG OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task LogEventAsync(UsbLog log)
    {
        var collection = GetCollection<UsbLog>("usb_logs");
        await collection.InsertOneAsync(log);
    }

    public async Task<List<UsbLog>> GetLogsAsync(int limit = 100, string? serialNumber = null)
    {
        var collection = GetCollection<UsbLog>("usb_logs");
        var filter = serialNumber != null
            ? Builders<UsbLog>.Filter.Eq(x => x.SerialNumber, serialNumber)
            : Builders<UsbLog>.Filter.Empty;

        return await collection
            .Find(filter)
            .SortByDescending(x => x.Timestamp)
            .Limit(limit)
            .ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // AGENT OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<Agent?> GetAgentAsync(string agentId)
    {
        var collection = GetCollection<Agent>("agents");
        return await collection.Find(x => x.AgentId == agentId).FirstOrDefaultAsync();
    }

    public async Task<List<Agent>> GetAllAgentsAsync()
    {
        var collection = GetCollection<Agent>("agents");
        return await collection.Find(_ => true).ToListAsync();
    }

    public async Task<Agent> RegisterAgentAsync(Agent agent)
    {
        var collection = GetCollection<Agent>("agents");
        
        // Check if exists
        var existing = await GetAgentAsync(agent.AgentId);
        if (existing != null)
        {
            // Update existing
            var update = Builders<Agent>.Update
                .Set(x => x.MachineName, agent.MachineName)
                .Set(x => x.IpAddress, agent.IpAddress)
                .Set(x => x.Status, "Online")
                .Set(x => x.LastSeen, DateTime.UtcNow);

            await collection.UpdateOneAsync(x => x.AgentId == agent.AgentId, update);
            return existing;
        }

        await collection.InsertOneAsync(agent);
        return agent;
    }

    public async Task UpdateAgentStatusAsync(string agentId, string status)
    {
        var collection = GetCollection<Agent>("agents");
        var update = Builders<Agent>.Update
            .Set(x => x.Status, status)
            .Set(x => x.LastSeen, DateTime.UtcNow);

        await collection.UpdateOneAsync(x => x.AgentId == agentId, update);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // GROUP OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<DeviceGroup>> GetGroupsAsync()
    {
        var collection = GetCollection<DeviceGroup>("groups");
        return await collection.Find(_ => true).ToListAsync();
    }

    public async Task<DeviceGroup> CreateGroupAsync(DeviceGroup group)
    {
        var collection = GetCollection<DeviceGroup>("groups");
        await collection.InsertOneAsync(group);
        return group;
    }

    public async Task<bool> AddAgentToGroupAsync(string groupId, string agentId)
    {
        var collection = GetCollection<DeviceGroup>("groups");
        var update = Builders<DeviceGroup>.Update.AddToSet(x => x.Members, agentId);
        var result = await collection.UpdateOneAsync(x => x.Id == groupId, update);
        return result.ModifiedCount > 0;
    }
}
