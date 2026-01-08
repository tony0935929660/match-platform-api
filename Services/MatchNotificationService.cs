using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.Helpers;
using System.ComponentModel;
using System.Reflection;

namespace MatchPlatformApi.Services;

public class MatchNotificationService : IMatchNotificationService
{
    private readonly AppDbContext _context;
    private readonly ILineNotificationService _lineNotificationService;
    private readonly ILogger<MatchNotificationService> _logger;

    public MatchNotificationService(
        AppDbContext context,
        ILineNotificationService lineNotificationService,
        ILogger<MatchNotificationService> logger)
    {
        _context = context;
        _lineNotificationService = lineNotificationService;
        _logger = logger;
    }

    public async Task SendUpcomingMatchRemindersAsync()
    {
        try
        {
            // 取得 UTC 時間的現在時刻（因為資料庫儲存的是 UTC+0）
            var nowUtc = DateTime.UtcNow;

            // 計算提醒時間範圍（開賽前 20 分鐘到 90 分鐘之間的比賽）
            var reminderStartTime = nowUtc.AddMinutes(20);
            var reminderEndTime = nowUtc.AddMinutes(90);

            var nowInTaipei = TimeZoneHelper.ConvertToTaipeiTime(nowUtc);
            var startInTaipei = TimeZoneHelper.ConvertToTaipeiTime(reminderStartTime);
            var endInTaipei = TimeZoneHelper.ConvertToTaipeiTime(reminderEndTime);

            _logger.LogInformation(
                "Checking for matches starting between {StartTime} and {EndTime} (UTC: {UtcStart} - {UtcEnd}, Taipei: {TaipeiStart} - {TaipeiEnd})", 
                reminderStartTime, 
                reminderEndTime,
                reminderStartTime,
                reminderEndTime,
                startInTaipei,
                endInTaipei);

            // 查詢即將開始且尚未發送提醒的比賽（使用 UTC 時間查詢）
            var upcomingMatches = await _context.Matches
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .Where(m => m.DateTime >= reminderStartTime 
                         && m.DateTime <= reminderEndTime
                         && !m.IsReminderSent)  // 只查詢尚未發送提醒的比賽
                .ToListAsync();

            if (!upcomingMatches.Any())
            {
                _logger.LogInformation("No upcoming matches found for reminder (or all reminders already sent)");
                return;
            }

            _logger.LogInformation("Found {Count} upcoming matches that need reminders", upcomingMatches.Count);

            // 為每場比賽發送提醒
            foreach (var match in upcomingMatches)
            {
                await SendMatchReminderToParticipantsAsync(match.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sending upcoming match reminders");
        }
    }

    public async Task SendMatchReminderToParticipantsAsync(int matchId)
    {
        try
        {
            var match = await _context.Matches
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null)
            {
                _logger.LogWarning("Match not found: {MatchId}", matchId);
                return;
            }

            // 轉換為台灣時間顯示
            var matchTimeInTaipei = TimeZoneHelper.ConvertToTaipeiTime(match.DateTime);
            var endTimeInTaipei = TimeZoneHelper.ConvertToTaipeiTime(match.EndDateTime);

            // 建立提醒訊息
            var message = CreateMatchReminderMessage(match, matchTimeInTaipei, endTimeInTaipei);

            // 建立 Flex Message（更美觀的訊息格式）
            var flexMessage = CreateMatchReminderFlexMessage(match, matchTimeInTaipei, endTimeInTaipei);

            // 發送給所有參與者（使用 LineId 作為 LINE User ID）
            var participants = match.Participants
                .Where(p => !string.IsNullOrEmpty(p.User.LineId))
                .ToList();
            
            if (!participants.Any())
            {
                _logger.LogWarning("No participants with LINE ID found for match: {MatchId}", matchId);
                return;
            }

            _logger.LogInformation(
                "Sending reminder to {Count} participants for match: {MatchName}", 
                participants.Count, 
                match.Name);

            var sentSuccessfully = false;
            foreach (var participant in participants)
            {
                // 優先使用 Flex Message，失敗則使用文字訊息
                var success = await _lineNotificationService.SendFlexMessageAsync(
                    participant.User.LineId, 
                    flexMessage);

                if (!success)
                {
                    _logger.LogWarning(
                        "Failed to send flex message, trying text message for user: {LineId}", 
                        participant.User.LineId);
                    success = await _lineNotificationService.SendPushMessageAsync(
                        participant.User.LineId, 
                        message);
                }

                // 只要有一個成功就算成功
                if (success)
                {
                    sentSuccessfully = true;
                }
            }

            // 更新比賽的提醒狀態
            if (sentSuccessfully)
            {
                match.IsReminderSent = true;
                match.ReminderSentAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                
                _logger.LogInformation(
                    "Successfully marked reminder as sent for match: {MatchId} at {SentAt}", 
                    matchId, 
                    match.ReminderSentAt);
            }

            _logger.LogInformation("Completed sending reminders for match: {MatchId}", matchId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sending match reminder for match: {MatchId}", matchId);
        }
    }

    private string CreateMatchReminderMessage(
        Models.Match match, 
        DateTime matchTime, 
        DateTime endTime)
    {
        var sportName = GetEnumDescription(match.Sport);
        var unitName = GetEnumDescription(match.Unit);

        return $@"活動提醒

📅 活動名稱：{match.Name}
🏀 運動類型：{sportName}
📍 場地：{match.Court}
🗺️  地址：{match.Address}
⏰ 時間：{matchTime:yyyy/MM/dd HH:mm} - {endTime:HH:mm}
💰 費用：${match.Price} / {unitName}

請準時參加，期待與您相見！";
    }

    private object CreateMatchReminderFlexMessage(
        Models.Match match, 
        DateTime matchTime, 
        DateTime endTime)
    {
        var sportName = GetEnumDescription(match.Sport);
        var unitName = GetEnumDescription(match.Unit);

        return new
        {
            type = "bubble",
            hero = new
            {
                type = "box",
                layout = "vertical",
                contents = new object[]
                {
                    new
                    {
                        type = "text",
                        text = "活動提醒",
                        weight = "bold",
                        size = "xl",
                        color = "#ffffff"
                    }
                },
                backgroundColor = "#0084ff",
                paddingAll = "20px"
            },
            body = new
            {
                type = "box",
                layout = "vertical",
                contents = new object[]
                {
                    new
                    {
                        type = "text",
                        text = match.Name,
                        weight = "bold",
                        size = "lg",
                        wrap = true
                    },
                    new
                    {
                        type = "box",
                        layout = "vertical",
                        margin = "lg",
                        spacing = "sm",
                        contents = new object[]
                        {
                            new
                            {
                                type = "box",
                                layout = "baseline",
                                spacing = "sm",
                                contents = new object[]
                                {
                                    new
                                    {
                                        type = "text",
                                        text = "🏀",
                                        flex = 0,
                                        size = "sm"
                                    },
                                    new
                                    {
                                        type = "text",
                                        text = sportName,
                                        wrap = true,
                                        color = "#666666",
                                        size = "sm",
                                        flex = 5
                                    }
                                }
                            },
                            new
                            {
                                type = "box",
                                layout = "baseline",
                                spacing = "sm",
                                contents = new object[]
                                {
                                    new
                                    {
                                        type = "text",
                                        text = "📍",
                                        flex = 0,
                                        size = "sm"
                                    },
                                    new
                                    {
                                        type = "text",
                                        text = match.Court,
                                        wrap = true,
                                        color = "#666666",
                                        size = "sm",
                                        flex = 5
                                    }
                                }
                            },
                            new
                            {
                                type = "box",
                                layout = "baseline",
                                spacing = "sm",
                                contents = new object[]
                                {
                                    new
                                    {
                                        type = "text",
                                        text = "🗺️",
                                        flex = 0,
                                        size = "sm"
                                    },
                                    new
                                    {
                                        type = "text",
                                        text = match.Address,
                                        wrap = true,
                                        color = "#666666",
                                        size = "sm",
                                        flex = 5
                                    }
                                }
                            },
                            new
                            {
                                type = "box",
                                layout = "baseline",
                                spacing = "sm",
                                contents = new object[]
                                {
                                    new
                                    {
                                        type = "text",
                                        text = "⏰",
                                        flex = 0,
                                        size = "sm"
                                    },
                                    new
                                    {
                                        type = "text",
                                        text = $"{matchTime:yyyy/MM/dd HH:mm} - {endTime:HH:mm}",
                                        wrap = true,
                                        color = "#666666",
                                        size = "sm",
                                        flex = 5
                                    }
                                }
                            },
                            new
                            {
                                type = "box",
                                layout = "baseline",
                                spacing = "sm",
                                contents = new object[]
                                {
                                    new
                                    {
                                        type = "text",
                                        text = "💰",
                                        flex = 0,
                                        size = "sm"
                                    },
                                    new
                                    {
                                        type = "text",
                                        text = $"${match.Price} / {unitName}",
                                        wrap = true,
                                        color = "#666666",
                                        size = "sm",
                                        flex = 5
                                    }
                                }
                            }
                        }
                    }
                }
            },
            footer = new
            {
                type = "box",
                layout = "vertical",
                spacing = "sm",
                contents = new object[]
                {
                    new
                    {
                        type = "text",
                        text = "請準時參加，期待與您相見！",
                        color = "#aaaaaa",
                        size = "xs",
                        align = "center"
                    }
                },
                flex = 0
            }
        };
    }

    /// <summary>
    /// 取得 Enum 的中文描述
    /// </summary>
    private string GetEnumDescription(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field == null) return value.ToString();

        var attribute = field.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description ?? value.ToString();
    }
}
