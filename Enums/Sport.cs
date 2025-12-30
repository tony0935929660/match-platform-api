using System.ComponentModel;
using MatchPlatformApi.Attributes;

namespace MatchPlatformApi.Enums;

public enum Sport
{
    [Description("羽球")]
    [ValidGrades(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18)]
    Badminton = 1,
    
    [Description("網球")]
    [ValidGrades(1.0f, 1.5f, 2.0f, 2.5f, 3.0f, 3.5f, 4.0f, 4.5f, 5.0f, 5.5f, 6.0f, 7.0f)]
    Tennis = 2,
}

