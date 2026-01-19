using System.Text.Json;
using System.Net.Http.Headers;
using System.Collections.Generic;
using MatchPlatformApi.DTOs;

namespace MatchPlatformApi.Services;

public interface ILineService
{
    Task<LineUserProfile?> GetUserProfileAsync(string accessToken);
    Task<bool> ValidateAccessTokenAsync(string accessToken);
    Task<LineAccessTokenResponse?> ExchangeCodeForAccessTokenAsync(string code, string redirectUri);
}

public class LineService : ILineService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LineService> _logger;
    private const string LINE_API_BASE_URL = "https://api.line.me/v2";
    private const string LINE_OAUTH_TOKEN_URL = "https://api.line.me/oauth2/v2.1/token";

    public LineService(HttpClient httpClient, ILogger<LineService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<LineUserProfile?> GetUserProfileAsync(string accessToken)
    {
        try
        {
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

            var response = await _httpClient.GetAsync($"{LINE_API_BASE_URL}/profile");
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to get LINE user profile. Status: {StatusCode}", response.StatusCode);
                return null;
            }

            var jsonContent = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var lineProfile = JsonSerializer.Deserialize<LineApiProfile>(jsonContent, options);
            
            if (lineProfile == null)
            {
                _logger.LogWarning("Failed to deserialize LINE user profile");
                return null;
            }

            return new LineUserProfile(
                lineProfile.UserId,
                lineProfile.DisplayName,
                lineProfile.PictureUrl,
                lineProfile.StatusMessage
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting LINE user profile");
            return null;
        }
    }

    public async Task<bool> ValidateAccessTokenAsync(string accessToken)
    {
        try
        {
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

            var response = await _httpClient.GetAsync($"{LINE_API_BASE_URL}/oauth/verify");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while validating LINE access token");
            return false;
        }
    }

    public async Task<LineAccessTokenResponse?> ExchangeCodeForAccessTokenAsync(string code, string redirectUri)
    {
        try
        {
            var clientId = Environment.GetEnvironmentVariable("LINE_CLIENT_ID") ?? "";
            var clientSecret = Environment.GetEnvironmentVariable("LINE_CLIENT_SECRET") ?? "";

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                _logger.LogError("LINE client id/secret not configured in environment variables");
                return null;
            }

            var form = new Dictionary<string, string>
            {
                { "grant_type", "authorization_code" },
                { "code", code },
                { "redirect_uri", redirectUri },
                { "client_id", clientId },
                { "client_secret", clientSecret }
            };

            var content = new FormUrlEncodedContent(form);
            var response = await _httpClient.PostAsync(LINE_OAUTH_TOKEN_URL, content);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to exchange code for access token. Status: {StatusCode}", response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var token = JsonSerializer.Deserialize<LineAccessTokenResponse>(json, options);

            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while exchanging code for access token");
            return null;
        }
    }

    private record LineApiProfile(
        string UserId,
        string DisplayName,
        string? PictureUrl,
        string? StatusMessage
    );
}
