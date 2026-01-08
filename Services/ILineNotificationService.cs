namespace MatchPlatformApi.Services;

public interface ILineNotificationService
{
    /// <summary>
    /// 發送 LINE 推播訊息
    /// </summary>
    Task<bool> SendPushMessageAsync(string lineUserId, string message);
    
    /// <summary>
    /// 發送 LINE 推播訊息（使用 Flex Message）
    /// </summary>
    Task<bool> SendFlexMessageAsync(string lineUserId, object flexMessage);
    
    /// <summary>
    /// 批次發送推播訊息
    /// </summary>
    Task<Dictionary<string, bool>> SendBatchPushMessagesAsync(List<string> lineUserIds, string message);
}
