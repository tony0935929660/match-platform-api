using System.ComponentModel;

namespace MatchPlatformApi.Enums;

public enum GroupRole
{
    [Description("成員")]
    Member = 1,
    
    [Description("管理員")]
    Admin = 2
}
