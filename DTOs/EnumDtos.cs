namespace MatchPlatformApi.DTOs;

/// <summary>
/// 運動資訊回應
/// </summary>
public record SportInfoResponse(
    int Value,
    string Name,
    string DisplayName,
    float[] ValidGrades
);
