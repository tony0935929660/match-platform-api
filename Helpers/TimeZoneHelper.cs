namespace MatchPlatformApi.Helpers;

/// <summary>
/// 時區處理輔助類別
/// </summary>
public static class TimeZoneHelper
{
    // 台灣時區
    private static readonly TimeZoneInfo TaipeiTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Taipei");

    /// <summary>
    /// 取得當前台灣時間（用於資料庫儲存和所有時間操作）
    /// </summary>
    public static DateTime Now => GetTaipeiNow();

    /// <summary>
    /// 取得當前台灣時間
    /// </summary>
    public static DateTime GetTaipeiNow()
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TaipeiTimeZone);
    }

    /// <summary>
    /// 將 UTC 時間轉換為台灣時間
    /// </summary>
    public static DateTime ConvertToTaipeiTime(DateTime utcDateTime)
    {
        if (utcDateTime.Kind != DateTimeKind.Utc)
        {
            utcDateTime = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        }
        return TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, TaipeiTimeZone);
    }

    /// <summary>
    /// 將台灣時間轉換為 UTC 時間
    /// </summary>
    public static DateTime ConvertToUtc(DateTime taipeiDateTime)
    {
        // 如果 Kind 是 Unspecified，明確指定為 Unspecified（視為台灣本地時間）
        if (taipeiDateTime.Kind == DateTimeKind.Unspecified)
        {
            taipeiDateTime = DateTime.SpecifyKind(taipeiDateTime, DateTimeKind.Unspecified);
        }
        // 如果 Kind 是 Utc，直接返回
        else if (taipeiDateTime.Kind == DateTimeKind.Utc)
        {
            return taipeiDateTime;
        }
        
        return TimeZoneInfo.ConvertTimeToUtc(taipeiDateTime, TaipeiTimeZone);
    }

    /// <summary>
    /// 將任意時區時間轉換為台灣時間
    /// </summary>
    public static DateTime ConvertToTaipeiTime(DateTime dateTime, TimeZoneInfo sourceTimeZone)
    {
        var utcTime = TimeZoneInfo.ConvertTimeToUtc(dateTime, sourceTimeZone);
        return TimeZoneInfo.ConvertTimeFromUtc(utcTime, TaipeiTimeZone);
    }

    /// <summary>
    /// 取得台灣時區資訊
    /// </summary>
    public static TimeZoneInfo GetTaipeiTimeZone()
    {
        return TaipeiTimeZone;
    }
}
