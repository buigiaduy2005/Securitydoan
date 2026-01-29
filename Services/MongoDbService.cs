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
        var connectionString = configuration["MongoDB:ConnectionString"];
        var databaseName = configuration["MongoDB:DatabaseName"];

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);

        _logger.LogInformation("Connected to MongoDB database: {DatabaseName}", databaseName);
    }

    public IMongoCollection<UsbRequest> UsbRequests => 
        _database.GetCollection<UsbRequest>("usb_requests");

    public IMongoCollection<WhitelistEntry> Whitelist => 
        _database.GetCollection<WhitelistEntry>("whitelist");

    public IMongoCollection<User> Users => 
        _database.GetCollection<User>("users");

    public IMongoCollection<AuditLog> AuditLogs => 
        _database.GetCollection<AuditLog>("audit_logs");
}
