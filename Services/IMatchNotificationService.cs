namespace MatchPlatformApi.Services;

public interface IMatchNotificationService
{
    /// <summary>
    /// 檢查並發送即將開始的比賽提醒
    /// </summary>
    Task SendUpcomingMatchRemindersAsync();
    
    /// <summary>
    /// 發送單場比賽的提醒給所有參與者
    /// </summary>
    Task SendMatchReminderToParticipantsAsync(int matchId);
}
