using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Services;
using System.Security.Claims;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILineService _lineService;
    private readonly ILogger<AuthController> _logger;
    private readonly IConfiguration _configuration;

    public AuthController(IAuthService authService, ILineService lineService, ILogger<AuthController> logger, IConfiguration configuration)
    {
        _authService = authService;
        _lineService = lineService;
        _logger = logger;
        _configuration = configuration;
    }

    [HttpPost("line-login")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LineLogin([FromBody] LineLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.RedirectUri))
        {
            return BadRequest(new { message = "Code and redirectUri are required" });
        }

        try
        {
            // 後端與 LINE 交換 access token
            var tokenResponse = await _lineService.ExchangeCodeForAccessTokenAsync(request.Code, request.RedirectUri);

            if (tokenResponse == null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
            {
                _logger.LogWarning("Failed to exchange LINE authorization code for access token");
                return Unauthorized(new { message = "Failed to exchange code for access token" });
            }

            // 使用 access token 完成登入
            var result = await _authService.LoginWithLineAsync(tokenResponse.AccessToken);
            
            if (result == null)
            {
                return Unauthorized(new { message = "Invalid LINE access token" });
            }
            
            _logger.LogInformation("User logged in successfully with LINE: {Name}", result.User.Name ?? result.User.LineName);
            _logger.LogInformation("Token: {Token}", result.Token);
            
            return Ok(new
            {
                success = true,
                message = "Login successful",
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during LINE login");
            return StatusCode(500, new { message = "Internal server error occurred during login" });
        }
    }

    [HttpPost("liff-login")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LiffLogin([FromBody] LiffLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
        {
            return BadRequest(new { message = "idToken is required" });
        }

        try
        {
            var lineIdentity = await _lineService.VerifyIdTokenAsync(request.IdToken);
            if (lineIdentity == null)
            {
                _logger.LogWarning("Failed to verify LINE id token during LIFF login");
                return Unauthorized(new { message = "Invalid LINE id token" });
            }

            var result = await _authService.LoginWithLineIdentityAsync(lineIdentity);
            if (result == null)
            {
                return Unauthorized(new { message = "Unable to login with LINE identity" });
            }

            _logger.LogInformation("User logged in successfully with LIFF: {Name}", result.User.Name ?? result.User.LineName);

            return Ok(new
            {
                success = true,
                message = "Login successful",
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during LIFF login");
            return StatusCode(500, new { message = "Internal server error occurred during login" });
        }
    }

    /// <summary>
    /// 測試登入端點 - 僅在開發環境使用
    /// </summary>
    [HttpPost("test-login")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> TestLogin([FromBody] TestLoginDto request)
    {
        // 只在開發環境允許使用
        var environment = _configuration["ASPNETCORE_ENVIRONMENT"] ?? "Production";
        if (environment != "Development" && environment != "Local")
        {
            _logger.LogWarning("Test login attempted in non-development environment: {Environment}", environment);
            return StatusCode(403, new { message = "Test login is only available in development environment" });
        }

        if (request.UserId == null && string.IsNullOrWhiteSpace(request.LineId))
        {
            return BadRequest(new { message = "UserId or LineId is required" });
        }

        try
        {
            var result = await _authService.TestLoginAsync(request.UserId, request.LineId);
            
            if (result == null)
            {
                return BadRequest(new { message = "User not found" });
            }

            _logger.LogInformation("Test login successful for user: {UserId}", result.User.Id);
            
            return Ok(new
            {
                success = true,
                message = "Test login successful",
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during test login");
            return StatusCode(500, new { message = "Internal server error occurred during test login" });
        }
    }
}
