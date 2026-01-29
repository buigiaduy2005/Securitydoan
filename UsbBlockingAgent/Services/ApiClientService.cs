using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using UsbBlockingAgent.Models;

namespace UsbBlockingAgent.Services;

/// <summary>
/// HTTP Client để giao tiếp với Server API
/// </summary>
public class ApiClientService : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _serverUrl;
    private string? _token;

    public ApiClientService(string serverUrl)
    {
        _serverUrl = serverUrl.TrimEnd('/');
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_serverUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_token);

    /// <summary>
    /// Login với agent credentials
    /// </summary>
    public async Task<bool> LoginAsync(string agentId, string password, string machineName, string? ipAddress)
    {
        try
        {
            Console.WriteLine($"[API Client] Registering agent: {agentId}...");
            
            var response = await _httpClient.PostAsJsonAsync("/api/auth/agent/login", new
            {
                AgentId = agentId,
                Password = password,
                MachineName = machineName,
                IpAddress = ipAddress
            });

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    _token = result.Token;
                    _httpClient.DefaultRequestHeaders.Authorization = 
                        new AuthenticationHeaderValue("Bearer", _token);
                    Console.WriteLine("[API Client] Agent registered and authenticated successfully");
                    return true;
                }
            }

            Console.WriteLine($"[API Client] Registration failed: {response.StatusCode}");
            var error = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"[API Client] Error: {error}");
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Client] Connection error: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Gửi USB request lên server
    /// </summary>
    public async Task<ApiResponse?> SendUsbRequestAsync(CreateUsbRequestDto request)
    {
        try
        {
            Console.WriteLine($"[API Client] Sending USB request for device: {request.SerialNumber}...");
            
            var response = await _httpClient.PostAsJsonAsync("/api/usb/request", request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiResponse>();
                Console.WriteLine($"[API Client] Request sent. Status: {result?.Status}");
                return result;
            }

            Console.WriteLine($"[API Client] Failed to send request: {response.StatusCode}");
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Client] Error sending request: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Lấy whitelist của user
    /// </summary>
    public async Task<List<WhitelistEntry>?> GetWhitelistAsync(string userId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/usb/whitelist/{userId}");
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<WhitelistEntry>>();
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Client] Error getting whitelist: {ex.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

public class WhitelistEntry
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
