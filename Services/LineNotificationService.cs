using System.Text;
using System.Text.Json;

namespace MatchPlatformApi.Services;

public class LineNotificationService : ILineNotificationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LineNotificationService> _logger;
    private readonly IConfiguration _configuration;
    private const string LINE_MESSAGING_API_URL = "https://api.line.me/v2/bot/message";

    public LineNotificationService(
        HttpClient httpClient, 
        ILogger<LineNotificationService> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<bool> SendPushMessageAsync(string lineUserId, string message)
    {
        try
        {
            var channelAccessToken = _configuration["LineMessaging:ChannelAccessToken"];
            if (string.IsNullOrEmpty(channelAccessToken))
            {
                _logger.LogError("LINE Channel Access Token is not configured");
                return false;
            }

            var requestBody = new
            {
                to = lineUserId,
                messages = new[]
                {
                    new
                    {
                        type = "text",
                        text = message
                    }
                }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {channelAccessToken}");

            var response = await _httpClient.PostAsync($"{LINE_MESSAGING_API_URL}/push", content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning(
                    "Failed to send LINE push message. Status: {StatusCode}, Error: {Error}", 
                    response.StatusCode, 
                    errorContent);
                return false;
            }

            _logger.LogInformation("Successfully sent LINE push message to user: {LineUserId}", lineUserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sending LINE push message to user: {LineUserId}", lineUserId);
            return false;
        }
    }

    public async Task<bool> SendFlexMessageAsync(string lineUserId, object flexMessage)
    {
        try
        {
            var channelAccessToken = _configuration["LineMessaging:ChannelAccessToken"];
            if (string.IsNullOrEmpty(channelAccessToken))
            {
                _logger.LogError("LINE Channel Access Token is not configured");
                return false;
            }

            var requestBody = new
            {
                to = lineUserId,
                messages = new[]
                {
                    new
                    {
                        type = "flex",
                        altText = "比賽提醒通知",
                        contents = flexMessage
                    }
                }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {channelAccessToken}");

            var response = await _httpClient.PostAsync($"{LINE_MESSAGING_API_URL}/push", content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning(
                    "Failed to send LINE flex message. Status: {StatusCode}, Error: {Error}", 
                    response.StatusCode, 
                    errorContent);
                return false;
            }

            _logger.LogInformation("Successfully sent LINE flex message to user: {LineUserId}", lineUserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sending LINE flex message to user: {LineUserId}", lineUserId);
            return false;
        }
    }

    public async Task<Dictionary<string, bool>> SendBatchPushMessagesAsync(List<string> lineUserIds, string message)
    {
        var results = new Dictionary<string, bool>();
        
        // LINE API 建議不要同時發送太多請求，使用批次處理
        var batchSize = 10;
        for (int i = 0; i < lineUserIds.Count; i += batchSize)
        {
            var batch = lineUserIds.Skip(i).Take(batchSize).ToList();
            var tasks = batch.Select(async lineUserId =>
            {
                var success = await SendPushMessageAsync(lineUserId, message);
                return new { LineUserId = lineUserId, Success = success };
            });

            var batchResults = await Task.WhenAll(tasks);
            foreach (var result in batchResults)
            {
                results[result.LineUserId] = result.Success;
            }

            // 避免 API rate limiting
            if (i + batchSize < lineUserIds.Count)
            {
                await Task.Delay(1000);
            }
        }

        return results;
    }
}
