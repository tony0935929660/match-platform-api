using System.ComponentModel;

namespace MatchPlatformApi.Emums;

public enum Role
{
    [Description("主辦人")]
    Host = 1,
    
    [Description("參與者")]
    Participant = 2,
    
    [Description("候補")]
    Alternative = 3
}
