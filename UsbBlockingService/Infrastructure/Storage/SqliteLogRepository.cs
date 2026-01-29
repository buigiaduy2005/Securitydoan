// ═══════════════════════════════════════════════════════════════════════════
// SQLITE LOG REPOSITORY - Lưu log USB vào SQLite
// Infrastructure/Storage/SqliteLogRepository.cs
// ═══════════════════════════════════════════════════════════════════════════

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Entities;

namespace UsbBlockingService.Infrastructure.Storage;

public class SqliteLogRepository
{
    private readonly ILogger<SqliteLogRepository> _logger;
    private readonly string _connectionString;

    public SqliteLogRepository(ILogger<SqliteLogRepository> logger)
    {
        _logger = logger;
        
        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "UsbBlockingService");
        
        Directory.CreateDirectory(dataFolder);
        var dbPath = Path.Combine(dataFolder, "logs.db");
        _connectionString = $"Data Source={dbPath}";
        
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var createTableSql = @"
                CREATE TABLE IF NOT EXISTS UsbLogs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SerialNumber TEXT NOT NULL,
                    DeviceName TEXT,
                    EventType INTEGER NOT NULL,
                    MachineName TEXT,
                    UserName TEXT,
                    Timestamp TEXT NOT NULL,
                    Notes TEXT,
                    IsSynced INTEGER DEFAULT 0
                );
                
                CREATE INDEX IF NOT EXISTS idx_timestamp ON UsbLogs(Timestamp);
                CREATE INDEX IF NOT EXISTS idx_serial ON UsbLogs(SerialNumber);
            ";

            using var command = new SqliteCommand(createTableSql, connection);
            command.ExecuteNonQuery();

            _logger.LogInformation("✓ USB Log database initialized");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize log database");
        }
    }

    /// <summary>
    /// Ghi log sự kiện USB
    /// </summary>
    public async Task LogEventAsync(UsbLog log)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                INSERT INTO UsbLogs 
                (SerialNumber, DeviceName, EventType, MachineName, UserName, Timestamp, Notes, IsSynced)
                VALUES (@serial, @name, @type, @machine, @user, @timestamp, @notes, 0)";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@serial", log.SerialNumber);
            command.Parameters.AddWithValue("@name", log.DeviceName ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@type", (int)log.EventType);
            command.Parameters.AddWithValue("@machine", log.MachineName ?? Environment.MachineName);
            command.Parameters.AddWithValue("@user", log.UserName ?? Environment.UserName);
            command.Parameters.AddWithValue("@timestamp", log.Timestamp.ToString("o"));
            command.Parameters.AddWithValue("@notes", log.Notes ?? (object)DBNull.Value);

            await command.ExecuteNonQueryAsync();
            
            _logger.LogDebug("Logged USB event: {EventType} - {Serial}", log.EventType, log.SerialNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log USB event");
        }
    }

    /// <summary>
    /// Lấy logs chưa sync để gửi lên server
    /// </summary>
    public async Task<IEnumerable<UsbLog>> GetUnsyncedLogsAsync()
    {
        var logs = new List<UsbLog>();

        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "SELECT * FROM UsbLogs WHERE IsSynced = 0 ORDER BY Timestamp LIMIT 100";

            using var command = new SqliteCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                logs.Add(new UsbLog
                {
                    Id = reader.GetInt64(0),
                    SerialNumber = reader.GetString(1),
                    DeviceName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    EventType = (UsbEventType)reader.GetInt32(3),
                    MachineName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    UserName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    Timestamp = DateTime.Parse(reader.GetString(6)),
                    Notes = reader.IsDBNull(7) ? null : reader.GetString(7),
                    IsSynced = reader.GetInt64(8) == 1
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get unsynced logs");
        }

        return logs;
    }

    /// <summary>
    /// Đánh dấu logs đã sync
    /// </summary>
    public async Task MarkAsSyncedAsync(IEnumerable<long> logIds)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = $"UPDATE UsbLogs SET IsSynced = 1 WHERE Id IN ({string.Join(",", logIds)})";

            using var command = new SqliteCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to mark logs as synced");
        }
    }

    /// <summary>
    /// Lấy lịch sử logs theo Serial
    /// </summary>
    public async Task<IEnumerable<UsbLog>> GetLogsBySerialAsync(string serialNumber, int limit = 50)
    {
        var logs = new List<UsbLog>();

        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"SELECT * FROM UsbLogs 
                WHERE SerialNumber = @serial 
                ORDER BY Timestamp DESC 
                LIMIT @limit";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@serial", serialNumber);
            command.Parameters.AddWithValue("@limit", limit);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                logs.Add(new UsbLog
                {
                    Id = reader.GetInt64(0),
                    SerialNumber = reader.GetString(1),
                    DeviceName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    EventType = (UsbEventType)reader.GetInt32(3),
                    MachineName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    UserName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    Timestamp = DateTime.Parse(reader.GetString(6)),
                    Notes = reader.IsDBNull(7) ? null : reader.GetString(7),
                    IsSynced = reader.GetInt64(8) == 1
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get logs by serial");
        }

        return logs;
    }

    /// <summary>
    /// Xóa logs cũ hơn số ngày chỉ định
    /// </summary>
    public async Task CleanupOldLogsAsync(int daysToKeep = 90)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var cutoffDate = DateTime.Now.AddDays(-daysToKeep).ToString("o");
            var sql = "DELETE FROM UsbLogs WHERE Timestamp < @cutoff AND IsSynced = 1";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@cutoff", cutoffDate);

            var deleted = await command.ExecuteNonQueryAsync();
            
            if (deleted > 0)
            {
                _logger.LogInformation("Cleaned up {Count} old log entries", deleted);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup old logs");
        }
    }
}
