using MatchPlatformApi.Models;
using System.Text.Json.Serialization;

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
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("expires_in")] int ExpiresIn,
    [property: JsonPropertyName("id_token")] string IdToken,
    [property: JsonPropertyName("refresh_token")] string RefreshToken,
    [property: JsonPropertyName("scope")] string Scope,
    [property: JsonPropertyName("token_type")] string TokenType
);
