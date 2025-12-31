using System.ComponentModel;

namespace MatchPlatformApi.Enums;

public enum MerchantStatus
{
    [Description("待審核")]
    Pending = 0,
    
    [Description("已核准")]
    Approved = 1,
    
    [Description("已拒絕")]
    Rejected = 2
}
