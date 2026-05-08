using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ProxmoxProvisioner.API.Application.Interfaces.Services;
using ProxmoxProvisioner.API.Common.Exceptions;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Application.Services;

public class WireGuardService : IWireGuardService
{
    private readonly HttpClient _httpClient;
    private readonly WireGuardSettings _settings;
    private readonly ILogger<WireGuardService> _logger;

    public WireGuardService(
        HttpClient httpClient,
        IOptions<WireGuardSettings> settings,
        ILogger<WireGuardService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;

        _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.Username}:{_settings.Password}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<WireGuardClientData> CreateClientAsync(string name)
    {
        _logger.LogInformation("Creating WireGuard client: {Name}", name);

        var expiresAt = DateTimeOffset.UtcNow.AddYears(1).ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
        var response = await _httpClient.PostAsJsonAsync("/api/client", new { name, expiresAt });

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("WireGuard create client failed with status {StatusCode}: {Body}",
                (int)response.StatusCode, errorBody);

            if ((int)response.StatusCode == 400)
            {
                var message = TryExtractMessage(errorBody) ?? "WireGuard validation error";
                throw new BadRequestAppException(message);
            }
        }
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<WireGuardClientData>()
            ?? throw new InvalidOperationException("Failed to deserialize WireGuard response");
    }

    public async Task<WireGuardClientData> GetClientAsync(string wgClientId)
    {
        _logger.LogInformation("Getting WireGuard client: {ClientId}", wgClientId);

        var response = await _httpClient.GetAsync($"/api/client/{wgClientId}");
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<WireGuardClientData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Failed to deserialize WireGuard response");
    }

    public async Task<IReadOnlyList<WireGuardClientData>> GetClientsAsync()
    {
        _logger.LogInformation("Getting WireGuard clients list");

        var response = await _httpClient.GetAsync("/api/client");
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<WireGuardClientData>>()
            ?? throw new InvalidOperationException("Failed to deserialize WireGuard response");
    }

    public async Task EnableClientAsync(string wgClientId)
    {
        _logger.LogInformation("Enabling WireGuard client: {ClientId}", wgClientId);
        var response = await _httpClient.PostAsync($"/api/client/{wgClientId}/enable", null);
        response.EnsureSuccessStatusCode();
    }

    public async Task DisableClientAsync(string wgClientId)
    {
        _logger.LogInformation("Disabling WireGuard client: {ClientId}", wgClientId);
        var response = await _httpClient.PostAsync($"/api/client/{wgClientId}/disable", null);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteClientAsync(string wgClientId)
    {
        _logger.LogInformation("Deleting WireGuard client: {ClientId}", wgClientId);
        var response = await _httpClient.DeleteAsync($"/api/client/{wgClientId}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<string> GetConfigurationAsync(string wgClientId)
    {
        _logger.LogInformation("Getting WireGuard configuration for client: {ClientId}", wgClientId);
        var response = await _httpClient.GetAsync($"/api/client/{wgClientId}/configuration");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> GetQrCodeSvgAsync(string wgClientId)
    {
        _logger.LogInformation("Getting QR code for client: {ClientId}", wgClientId);
        var response = await _httpClient.GetAsync($"/api/client/{wgClientId}/qrcode.svg");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private static string? TryExtractMessage(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("message", out var message))
                return message.GetString();
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }
}
