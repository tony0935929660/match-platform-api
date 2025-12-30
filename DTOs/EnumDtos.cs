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

/// <summary>
/// 地區資訊回應
/// </summary>
public record AreaInfoResponse(
    int Value,
    string Name,
    string DisplayName
);
