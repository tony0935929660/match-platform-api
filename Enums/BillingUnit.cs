namespace MatchPlatformApi.Enums;

/// <summary>
/// 計費單位枚舉
/// </summary>
public enum BillingUnit
{
    /// <summary>
    /// 每人 (單次活動)
    /// </summary>
    PerPerson = 1,

    /// <summary>
    /// 總額 (單次活動)
    /// </summary>
    Total = 2,

    /// <summary>
    /// 每分鐘 (按分鐘計費)
    /// </summary>
    PerMinute = 3,

    /// <summary>
    /// 每小時 (按小時計費)
    /// </summary>
    PerHour = 4
}