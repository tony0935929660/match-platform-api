using System;
using MatchPlatformApi.Enums;
using MatchPlatformApi.Models;

namespace MatchPlatformApi.Helpers;

public static class MatchHelper
{
    /// <summary>
    /// 直接用 Match 物件計算每人應付金額
    /// </summary>
    public static int CalculateMatchFee(Match match, int peopleCount)
    {
        var startTime = match.DateTime;
        var endTime = match.EndDateTime;
        var unit = match.Unit;
        var price = match.Price;
        var duration = (endTime - startTime).TotalMinutes;
        switch (unit)
        {
            case BillingUnit.PerPerson:
                return price;
            case BillingUnit.Total:
                return peopleCount > 0 ? (int)Math.Ceiling((double)price / peopleCount) : 0;
            case BillingUnit.PerMinute:
                return (int)Math.Ceiling(price * duration);
            case BillingUnit.PerHour:
                return (int)Math.Ceiling(price * (duration / 60));
            default:
                return price;
        }
    }
}
