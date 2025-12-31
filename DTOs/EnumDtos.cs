namespace MatchPlatformApi.DTOs;

public record SportInfoResponse(
    int Value,
    string Name,
    string DisplayName,
    float[] ValidGrades
);

public record AreaInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

public record BillingUnitInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

public record RoleInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

public record MerchantStatusInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

public record GroupRoleInfoResponse(
    int Value,
    string Name,
    string DisplayName
);

public record PaymentTypeInfoResponse(
    int Value,
    string Name,
    string DisplayName
);
