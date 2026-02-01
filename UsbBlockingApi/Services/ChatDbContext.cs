// ═══════════════════════════════════════════════════════════════════════════
// CHAT DATABASE CONTEXT - Dual-Database Connection
// Services/ChatDbContext.cs
// ═══════════════════════════════════════════════════════════════════════════

using MongoDB.Driver;
using UsbBlockingApi.Models;

namespace UsbBlockingApi.Services;

/// <summary>
/// Database Context for Chat System - Connects to BOTH databases
/// </summary>
public class ChatDbContext
{
    private readonly IMongoDatabase _chatDb;
    private readonly IMongoDatabase _usbDb;
    private readonly ILogger<ChatDbContext> _logger;

    public ChatDbContext(IConfiguration configuration, ILogger<ChatDbContext> logger)
    {
        _logger = logger;

        var connectionString = configuration["MongoDB:ConnectionString"] ?? "mongodb://localhost:27017";
        var client = new MongoClient(connectionString);

        // Connect to BOTH databases on the same server
        _chatDb = client.GetDatabase("InsiderChatDb");
        _usbDb = client.GetDatabase("UsbBlockingDb");

        _logger.LogInformation("✓ Connected to InsiderChatDb and UsbBlockingDb");

        // Create indexes for chat collections
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        try
        {
            // ChatUser indexes
            var usersCollection = ChatUsers;
            usersCollection.Indexes.CreateOne(
                new CreateIndexModel<ChatUser>(
                    Builders<ChatUser>.IndexKeys.Ascending(x => x.Username),
                    new CreateIndexOptions { Unique = true }));

            usersCollection.Indexes.CreateOne(
                new CreateIndexModel<ChatUser>(
                    Builders<ChatUser>.IndexKeys.Ascending(x => x.LinkedAgentId)));

            // ChatMessage indexes
            var messagesCollection = ChatMessages;
            messagesCollection.Indexes.CreateMany(new[]
            {
                new CreateIndexModel<ChatMessage>(
                    Builders<ChatMessage>.IndexKeys.Ascending(x => x.ConversationId)),
                new CreateIndexModel<ChatMessage>(
                    Builders<ChatMessage>.IndexKeys.Descending(x => x.Timestamp))
            });

            // Conversation indexes
            var conversationsCollection = Conversations;
            conversationsCollection.Indexes.CreateOne(
                new CreateIndexModel<Conversation>(
                    Builders<Conversation>.IndexKeys.Descending(x => x.LastMessageAt)));

            // FeedPost indexes
            var postsCollection = FeedPosts;
            postsCollection.Indexes.CreateOne(
                new CreateIndexModel<FeedPost>(
                    Builders<FeedPost>.IndexKeys.Descending(x => x.CreatedAt)));

            _logger.LogDebug("Chat database indexes created");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not create some chat indexes");
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // CHAT DATABASE COLLECTIONS (InsiderChatDb)
    // ═══════════════════════════════════════════════════════════════════════

    public IMongoCollection<ChatUser> ChatUsers => _chatDb.GetCollection<ChatUser>("users");
    public IMongoCollection<ChatMessage> ChatMessages => _chatDb.GetCollection<ChatMessage>("messages");
    public IMongoCollection<Conversation> Conversations => _chatDb.GetCollection<Conversation>("conversations");
    public IMongoCollection<FeedPost> FeedPosts => _chatDb.GetCollection<FeedPost>("posts");
    public IMongoCollection<ChatAuditLog> ChatAuditLogs => _chatDb.GetCollection<ChatAuditLog>("audit_logs");

    // ═══════════════════════════════════════════════════════════════════════
    // USB DATABASE COLLECTIONS (UsbBlockingDb) - Read-Only for Cross-Check
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Access to agents collection for Insider Threat verification
    /// </summary>
    public IMongoCollection<Agent> Agents => _usbDb.GetCollection<Agent>("agents");

    /// <summary>
    /// Access to USB logs (optional, for audit trail)
    /// </summary>
    public IMongoCollection<UsbLog> UsbLogs => _usbDb.GetCollection<UsbLog>("usb_logs");
}
