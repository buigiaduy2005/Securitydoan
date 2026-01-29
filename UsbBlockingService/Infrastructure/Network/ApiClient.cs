// ═══════════════════════════════════════════════════════════════════════════
// API CLIENT - Gửi requests đến Server
// Infrastructure/Network/ApiClient.cs
// 
// Sử dụng HttpClient để gọi REST API
// ═══════════════════════════════════════════════════════════════════════════

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using UsbBlockingService.Core.Entities;
using UsbBlockingService.Core.Interfaces;

namespace UsbBlockingService.Infrastructure.Network;

public class ApiClient : IApiClient, IDisposable
{
    private readonly ILogger<ApiClient> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private string? _token;

    public bool IsConnected => !string.IsNullOrEmpty(_token);

    public ApiClient(ILogger<ApiClient> logger, string baseUrl)
    {
        _logger = logger;
        _baseUrl = baseUrl.TrimEnd('/');
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    /// <summary>
    /// Đăng nhập Agent và lấy JWT token
    /// </summary>
    public async Task<bool> LoginAsync(string agentId, string password, string machineName, string ipAddress)
    {
        try
        {
            var loginData = new
            {
                AgentId = agentId,
                Password = password,
                MachineName = machineName,
                IpAddress = ipAddress
            };

            var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/api/auth/agent/login", loginData);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    _token = result.Token;
                    _httpClient.DefaultRequestHeaders.Authorization = 
                        new AuthenticationHeaderValue("Bearer", _token);
                    
                    _logger.LogInformation("✓ Logged in to server successfully");
                    return true;
                }
            }

            _logger.LogWarning("✗ Login failed: {Status}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to connect to server: {Url}", _baseUrl);
            return false;
        }
    }

    /// <summary>
    /// Gửi yêu cầu cấp quyền USB lên server
    /// </summary>
    public async Task<UsbRequestResponse?> SendUsbRequestAsync(UsbDevice device)
    {
        try
        {
            var requestData = new
            {
                DeviceId = device.DeviceInstanceId,
                SerialNumber = device.SerialNumber,
                DeviceName = device.DeviceName,
                VendorId = device.VendorId,
                ProductId = device.ProductId,
                MachineName = Environment.MachineName
            };

            var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/api/usb/request", requestData);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<UsbRequestResponse>();
                _logger.LogInformation("✓ USB request sent. Status: {Status}", result?.Status);
                return result;
            }

            _logger.LogWarning("✗ USB request failed: {Status}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to send USB request");
            return null;
        }
    }

    /// <summary>
    /// Lấy danh sách whitelist từ server
    /// </summary>
    public async Task<IEnumerable<WhitelistEntry>> GetWhitelistAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync($"{_baseUrl}/api/usb/whitelist");

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<List<WhitelistEntry>>();
                _logger.LogInformation("✓ Got {Count} whitelist entries from server", result?.Count ?? 0);
                return result ?? new List<WhitelistEntry>();
            }

            _logger.LogWarning("✗ Failed to get whitelist: {Status}", response.StatusCode);
            return new List<WhitelistEntry>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "✗ Failed to get whitelist from server");
            return new List<WhitelistEntry>();
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
    }
}
