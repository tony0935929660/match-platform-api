using System.ComponentModel;

namespace MatchPlatformApi.Enums;

public enum BillingUnit
{
    [Description("每人")]
    PerPerson = 1,

    [Description("總額")]
    Total = 2,

    [Description("每分鐘")]
    PerMinute = 3,

    [Description("每小時")]
    PerHour = 4
}