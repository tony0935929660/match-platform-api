using MatchPlatformApi.Helpers;

namespace MatchPlatformApi.Extensions;

/// <summary>
/// DateTime 擴展方法
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    /// 將 UTC 時間轉換為台北時間（用於 API 回應）
    /// </summary>
    public static DateTime ToTaipeiTime(this DateTime utcDateTime)
    {
        return TimeZoneHelper.ConvertToTaipeiTime(utcDateTime);
    }

    /// <summary>
    /// 將可空的 UTC 時間轉換為台北時間
    /// </summary>
    public static DateTime? ToTaipeiTime(this DateTime? utcDateTime)
    {
        return utcDateTime.HasValue 
            ? TimeZoneHelper.ConvertToTaipeiTime(utcDateTime.Value) 
            : null;
    }
}
