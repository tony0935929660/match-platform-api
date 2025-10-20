using System.Text.Json;
using MatchPlatformApi.DTOs;

namespace MatchPlatformApi.Services;

public interface ILineService
{
    Task<LineUserProfile?> GetUserProfileAsync(string accessToken);
    Task<bool> ValidateAccessTokenAsync(string accessToken);
}

public class LineService : ILineService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LineService> _logger;
    private const string LINE_API_BASE_URL = "https://api.line.me/v2";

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

    private record LineApiProfile(
        string UserId,
        string DisplayName,
        string? PictureUrl,
        string? StatusMessage
    );
}
