namespace MatchPlatformApi.Attributes;

/// <summary>
/// 定義運動的有效級別列表
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class ValidGradesAttribute : Attribute
{
    public float[] Grades { get; }

    public ValidGradesAttribute(params float[] grades)
    {
        Grades = grades;
    }
}
