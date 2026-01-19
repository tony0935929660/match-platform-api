using MatchPlatformApi.Models;

namespace MatchPlatformApi.DTOs;

// 修改：前端傳授權碼與 redirectUri 給後端
public record LineLoginRequest(string Code, string RedirectUri);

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
