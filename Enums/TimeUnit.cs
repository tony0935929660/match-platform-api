namespace MatchPlatformApi.Enums;

/// <summary>
/// 時間單位枚舉
/// </summary>
public enum TimeUnit
{
    /// <summary>
    /// 一次性 (單次活動)
    /// </summary>
    Once = 1,

    /// <summary>
    /// 每分鐘 (按分鐘計費)
    /// </summary>
    PerMinute = 2,

    /// <summary>
    /// 每小時 (按小時計費)
    /// </summary>
    PerHour = 3
}
