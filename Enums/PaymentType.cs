using System.ComponentModel;

namespace MatchPlatformApi.Enums;

public enum PaymentType
{
    [Description("單次")]
    Single = 1,
    
    [Description("月繳")]
    Monthly = 2,
    
    [Description("季繳")]
    Quarterly = 3,
    
    [Description("半年繳")]
    SemiAnnual = 4,
    
    [Description("年繳")]
    Annual = 5
}
