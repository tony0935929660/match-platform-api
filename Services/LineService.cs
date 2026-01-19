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
    private readonly IConfiguration _configuration;
    private const string LINE_API_BASE_URL = "https://api.line.me/v2";
    private const string LINE_OAUTH_TOKEN_URL = "https://api.line.me/oauth2/v2.1/token";

    public LineService(HttpClient httpClient, ILogger<LineService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;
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
            // 優先從環境變數讀取，其次從 Configuration 讀取
            var clientId = Environment.GetEnvironmentVariable("LINE_CLIENT_ID") 
                ?? _configuration["LineLogin:ChannelId"] 
                ?? "";
            var clientSecret = Environment.GetEnvironmentVariable("LINE_CLIENT_SECRET") 
                ?? _configuration["LineLogin:ChannelSecret"] 
                ?? "";

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                _logger.LogError("LINE client id/secret not configured in environment variables or appsettings");
                return null;
            }

            _logger.LogInformation("Attempting to exchange LINE code. ClientId: {ClientId}, RedirectUri: {RedirectUri}", 
                clientId, redirectUri);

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
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to exchange code for access token. Status: {StatusCode}, RedirectUri: {RedirectUri}, Error: {Error}", 
                    response.StatusCode, redirectUri, errorContent);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            _logger.LogInformation("LINE token response received. Response length: {Length}", json.Length);
            
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var token = JsonSerializer.Deserialize<LineAccessTokenResponse>(json, options);

            if (token == null || string.IsNullOrWhiteSpace(token.AccessToken))
            {
                _logger.LogError("Failed to deserialize LINE token response or AccessToken is null. Response: {Response}", json);
                return null;
            }

            _logger.LogInformation("Successfully exchanged code for access token");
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
