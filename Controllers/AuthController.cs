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
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// LINE第三方登入
    /// </summary>
    /// <remarks>
    /// 使用LINE的Access Token進行第三方登入。
    /// 如果用戶不存在，系統會自動註冊新用戶。
    /// 
    /// 請求範例:
    /// 
    ///     POST /api/auth/line-login
    ///     {
    ///         "accessToken": "your_line_access_token_here"
    ///     }
    /// 
    /// </remarks>
    /// <param name="request">包含LINE Access Token的請求物件</param>
    /// <returns>包含JWT Token和用戶資料的響應</returns>
    /// <response code="200">登入成功，返回JWT Token和用戶資料</response>
    /// <response code="400">請求參數錯誤</response>
    /// <response code="401">LINE Access Token無效</response>
    /// <response code="500">伺服器內部錯誤</response>
    [HttpPost("line-login")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LineLogin([FromBody] LineLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AccessToken))
        {
            return BadRequest(new { message = "Access token is required" });
        }

        try
        {
            var result = await _authService.LoginWithLineAsync(request.AccessToken);
            
            if (result == null)
            {
                return Unauthorized(new { message = "Invalid LINE access token" });
            }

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

    /// <summary>
    /// 獲取當前登入用戶資料
    /// </summary>
    /// <remarks>
    /// 需要在Header中提供有效的JWT Token。
    /// 
    /// Authorization: Bearer {your_jwt_token}
    /// </remarks>
    /// <returns>當前登入用戶的基本資料</returns>
    /// <response code="200">成功獲取用戶資料</response>
    /// <response code="401">未授權或Token無效</response>
    /// <response code="500">伺服器內部錯誤</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            // 這裡可以從資料庫重新查詢最新的用戶資料
            return Ok(new
            {
                success = true,
                data = new
                {
                    id = userId,
                    lineId = User.FindFirst("line_id")?.Value,
                    nickname = User.FindFirst("nickname")?.Value
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user");
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// 驗證JWT Token是否有效
    /// </summary>
    /// <remarks>
    /// 檢查提供的JWT Token是否有效且未過期。
    /// 
    /// Authorization: Bearer {your_jwt_token}
    /// </remarks>
    /// <returns>Token驗證結果和用戶ID</returns>
    /// <response code="200">Token有效</response>
    /// <response code="401">Token無效或已過期</response>
    [HttpGet("validate")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    public IActionResult ValidateToken()
    {
        return Ok(new
        {
            success = true,
            message = "Token is valid",
            userId = User.FindFirst("sub")?.Value
        });
    }
}
