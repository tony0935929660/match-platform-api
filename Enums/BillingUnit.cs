using System.ComponentModel;

namespace MatchPlatformApi.Enums;

/// <summary>
/// 計費單位枚舉
/// </summary>
public enum BillingUnit
{
    /// <summary>
    /// 每人 (單次活動)
    /// </summary>
    [Description("每人")]
    PerPerson = 1,

    /// <summary>
    /// 總額 (單次活動)
    /// </summary>
    [Description("總額")]
    Total = 2,

    /// <summary>
    /// 每分鐘 (按分鐘計費)
    /// </summary>
    [Description("每分鐘")]
    PerMinute = 3,

    /// <summary>
    /// 每小時 (按小時計費)
    /// </summary>
    [Description("每小時")]
    PerHour = 4
}