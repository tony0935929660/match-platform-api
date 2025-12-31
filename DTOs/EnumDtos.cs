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

/// <summary>
/// 計費單位資訊回應
/// </summary>
public record BillingUnitInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

/// <summary>
/// 角色資訊回應
/// </summary>
public record RoleInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

/// <summary>
/// 商家狀態資訊回應
/// </summary>
public record MerchantStatusInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

/// <summary>
/// 球團角色資訊回應
/// </summary>
public record GroupRoleInfoResponse(
    int Value,
    string Name,
    string DisplayName
);