using MatchPlatformApi.Models;

namespace MatchPlatformApi.DTOs;

public record LineLoginRequest(string AccessToken);

public record LineUserProfile(
    string UserId,
    string DisplayName,
    string? PictureUrl,
    string? StatusMessage
);

public record AuthResponse(
    string Token,
    User User,
    MerchantDto? Merchant = null
);

public record LineAccessTokenResponse(
    string AccessToken,
    int ExpiresIn,
    string IdToken,
    string RefreshToken,
    string Scope,
    string TokenType
);
