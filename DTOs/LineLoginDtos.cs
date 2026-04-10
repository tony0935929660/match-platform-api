using MatchPlatformApi.Models;
using System.Text.Json.Serialization;

namespace MatchPlatformApi.DTOs;

// 修改：前端傳授權碼與 redirectUri 給後端
public record LineLoginRequest(string Code, string RedirectUri);

public record LiffLoginRequest(string IdToken);

public record LineUserProfile(
    string UserId,
    string DisplayName,
    string? PictureUrl,
    string? StatusMessage
);

public record LineIdentityProfile(
    string UserId,
    string DisplayName,
    string? PictureUrl,
    string? Email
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

public record LineIdTokenVerifyResponse(
    [property: JsonPropertyName("iss")] string Issuer,
    [property: JsonPropertyName("sub")] string Subject,
    [property: JsonPropertyName("aud")] string Audience,
    [property: JsonPropertyName("exp")] long ExpiresAt,
    [property: JsonPropertyName("iat")] long IssuedAt,
    [property: JsonPropertyName("nonce")] string? Nonce,
    [property: JsonPropertyName("amr")] string[]? AuthenticationMethods,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("picture")] string? Picture,
    [property: JsonPropertyName("email")] string? Email
);
