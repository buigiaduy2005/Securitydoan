// ═══════════════════════════════════════════════════════════════════════════
// SQLITE WHITELIST REPOSITORY - Lưu trữ Whitelist offline
// Infrastructure/Storage/SqliteWhitelistRepository.cs
// 
// Bộ nhớ đệm local giúp:
// 1. Vẫn chặn/cho phép USB khi mất kết nối server
// 2. Giảm tải cho server (không cần query mỗi lần cắm USB)
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Entities;
using UsbBlockingService.Core.Interfaces;

namespace UsbBlockingService.Infrastructure.Storage;

public class SqliteWhitelistRepository : IWhitelistRepository
{
    private readonly ILogger<SqliteWhitelistRepository> _logger;
    private readonly string _connectionString;
    private readonly string _dbPath;

    public SqliteWhitelistRepository(ILogger<SqliteWhitelistRepository> logger)
    {
        _logger = logger;
        
        // Lưu database trong thư mục ProgramData (có quyền ghi cho SYSTEM)
        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "UsbBlockingService");
        
        Directory.CreateDirectory(dataFolder);
        _dbPath = Path.Combine(dataFolder, "whitelist.db");
        _connectionString = $"Data Source={_dbPath}";
        
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var createTableSql = @"
                CREATE TABLE IF NOT EXISTS Whitelist (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SerialNumber TEXT NOT NULL UNIQUE,
                    DeviceName TEXT,
                    ApprovedBy TEXT,
                    ApprovedAt TEXT,
                    ExpiresAt TEXT,
                    Notes TEXT,
                    IsSyncedFromServer INTEGER DEFAULT 0
                );
                
                CREATE INDEX IF NOT EXISTS idx_serial ON Whitelist(SerialNumber);
            ";

            using var command = new SqliteCommand(createTableSql, connection);
            command.ExecuteNonQuery();

            _logger.LogInformation("✓ SQLite Whitelist database initialized: {Path}", _dbPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to initialize SQLite database");
            throw;
        }
    }

    /// <summary>
    /// Kiểm tra nhanh Serial có trong whitelist không
    /// </summary>
    public async Task<bool> IsWhitelistedAsync(string serialNumber)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT COUNT(*) FROM Whitelist 
                WHERE SerialNumber = @serial 
                AND (ExpiresAt IS NULL OR ExpiresAt > @now)";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@serial", serialNumber);
            command.Parameters.AddWithValue("@now", DateTime.Now.ToString("o"));

            var count = Convert.ToInt64(await command.ExecuteScalarAsync());
            return count > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking whitelist for {Serial}", serialNumber);
            return false;
        }
    }

    /// <summary>
    /// Thêm USB vào whitelist local
    /// </summary>
    public async Task AddAsync(WhitelistEntry entry)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                INSERT OR REPLACE INTO Whitelist 
                (SerialNumber, DeviceName, ApprovedBy, ApprovedAt, ExpiresAt, Notes, IsSyncedFromServer)
                VALUES (@serial, @name, @approvedBy, @approvedAt, @expiresAt, @notes, @synced)";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@serial", entry.SerialNumber);
            command.Parameters.AddWithValue("@name", entry.DeviceName ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@approvedBy", entry.ApprovedBy ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@approvedAt", entry.ApprovedAt.ToString("o"));
            command.Parameters.AddWithValue("@expiresAt", 
                entry.ExpiresAt?.ToString("o") ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@notes", entry.Notes ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@synced", entry.IsSyncedFromServer ? 1 : 0);

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("✓ Added to local whitelist: {Serial}", entry.SerialNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to add to whitelist: {Serial}", entry.SerialNumber);
            throw;
        }
    }

    /// <summary>
    /// Xóa USB khỏi whitelist (khi Admin revoke)
    /// </summary>
    public async Task RemoveAsync(string serialNumber)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "DELETE FROM Whitelist WHERE SerialNumber = @serial";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@serial", serialNumber);

            var affected = await command.ExecuteNonQueryAsync();
            if (affected > 0)
            {
                _logger.LogInformation("✓ Removed from local whitelist: {Serial}", serialNumber);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to remove from whitelist: {Serial}", serialNumber);
            throw;
        }
    }

    /// <summary>
    /// Lấy tất cả entries trong whitelist
    /// </summary>
    public async Task<IEnumerable<WhitelistEntry>> GetAllAsync()
    {
        var entries = new List<WhitelistEntry>();

        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "SELECT * FROM Whitelist";

            using var command = new SqliteCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                entries.Add(new WhitelistEntry
                {
                    Id = reader.GetInt64(0),
                    SerialNumber = reader.GetString(1),
                    DeviceName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    ApprovedBy = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    ApprovedAt = reader.IsDBNull(4) ? DateTime.MinValue : DateTime.Parse(reader.GetString(4)),
                    ExpiresAt = reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5)),
                    Notes = reader.IsDBNull(6) ? null : reader.GetString(6),
                    IsSyncedFromServer = reader.GetInt64(7) == 1
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to get whitelist");
        }

        return entries;
    }

    /// <summary>
    /// Đồng bộ whitelist từ server về local
    /// Xóa tất cả entries đã sync trước đó và thay bằng entries mới
    /// </summary>
    public async Task SyncFromServerAsync(IEnumerable<WhitelistEntry> entries)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            try
            {
                // Xóa tất cả entries đã sync từ server
                var deleteSql = "DELETE FROM Whitelist WHERE IsSyncedFromServer = 1";
                using (var deleteCmd = new SqliteCommand(deleteSql, connection, transaction))
                {
                    await deleteCmd.ExecuteNonQueryAsync();
                }

                // Thêm entries mới
                foreach (var entry in entries)
                {
                    entry.IsSyncedFromServer = true;
                    
                    var insertSql = @"
                        INSERT OR REPLACE INTO Whitelist 
                        (SerialNumber, DeviceName, ApprovedBy, ApprovedAt, ExpiresAt, Notes, IsSyncedFromServer)
                        VALUES (@serial, @name, @approvedBy, @approvedAt, @expiresAt, @notes, 1)";

                    using var insertCmd = new SqliteCommand(insertSql, connection, transaction);
                    insertCmd.Parameters.AddWithValue("@serial", entry.SerialNumber);
                    insertCmd.Parameters.AddWithValue("@name", entry.DeviceName ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@approvedBy", entry.ApprovedBy ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@approvedAt", entry.ApprovedAt.ToString("o"));
                    insertCmd.Parameters.AddWithValue("@expiresAt", 
                        entry.ExpiresAt?.ToString("o") ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@notes", entry.Notes ?? (object)DBNull.Value);

                    await insertCmd.ExecuteNonQueryAsync();
                }

                transaction.Commit();
                _logger.LogInformation("✓ Synced {Count} entries from server", entries.Count());
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to sync whitelist from server");
            throw;
        }
    }
}
