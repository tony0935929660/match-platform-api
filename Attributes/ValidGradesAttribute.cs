namespace MatchPlatformApi.Attributes;

[AttributeUsage(AttributeTargets.Field)]
public class ValidGradesAttribute : Attribute
{
    public float[] Grades { get; }

    public ValidGradesAttribute(params float[] grades)
    {
        Grades = grades;
    }
}
