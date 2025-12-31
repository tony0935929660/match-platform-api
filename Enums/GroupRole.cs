using System.ComponentModel;

namespace MatchPlatformApi.Enums;

/// <summary>
/// 球團角色枚舉
/// </summary>
public enum GroupRole
{
    /// <summary>
    /// 成員
    /// </summary>
    [Description("成員")]
    Member = 1,
    
    /// <summary>
    /// 管理員
    /// </summary>
    [Description("管理員")]
    Admin = 2
}
