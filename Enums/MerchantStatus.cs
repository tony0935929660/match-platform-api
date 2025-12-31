using System.ComponentModel;

namespace MatchPlatformApi.Enums;

public enum MerchantStatus
{
    /// <summary>
    /// 待審核
    /// </summary>
    [Description("待審核")]
    Pending = 0,
    
    /// <summary>
    /// 已核准
    /// </summary>
    [Description("已核准")]
    Approved = 1,
    
    /// <summary>
    /// 已拒絕
    /// </summary>
    [Description("已拒絕")]
    Rejected = 2
}
