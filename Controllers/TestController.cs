using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Services;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TestController : ControllerBase
{
    private readonly IJwtService _jwtService;
    private readonly ILogger<TestController> _logger;

    public TestController(IJwtService jwtService, ILogger<TestController> logger)
    {
        _jwtService = jwtService;
        _logger = logger;
    }

    /// <summary>
    /// 測試不需要認證的端點
    /// </summary>
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok(new
        {
            success = true,
            message = "Server is running",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// 測試需要認證的端點 - 檢查 token 是否有效
    /// </summary>
    [HttpGet("auth-test")]
    [Authorize]
    public IActionResult AuthTest()
    {
        try
        {
            // 避免重複的 claims，使用 GroupBy 來處理
            var claims = User.Claims.GroupBy(c => c.Type)
                .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(c => c.Value)));
                
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var subClaim = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var nameClaim = User.FindFirst(ClaimTypes.Name)?.Value;

            return Ok(new
            {
                success = true,
                message = "Authentication successful",
                claims = claims,
                userIdFromNameIdentifier = userIdClaim,
                userIdFromSub = subClaim,
                name = nameClaim,
                totalClaims = claims.Count,
                allClaimTypes = User.Claims.Select(c => c.Type).Distinct().ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in auth test");
            return StatusCode(500, new { message = "Internal server error", error = ex.Message });
        }
    }

    /// <summary>
    /// 測試 JWT token 解析 - 不需要認證，手動解析 token
    /// </summary>
    [HttpPost("parse-token")]
    public IActionResult ParseToken([FromBody] TokenTestRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Token))
            {
                return BadRequest(new { message = "Token is required" });
            }

            // 移除 Bearer 前綴（如果有的話）
            var token = request.Token.StartsWith("Bearer ") 
                ? request.Token.Substring(7) 
                : request.Token;

            // 嘗試解析 JWT token（不驗證簽名）
            var handler = new JwtSecurityTokenHandler();
            
            if (!handler.CanReadToken(token))
            {
                return BadRequest(new { message = "Invalid JWT token format" });
            }

            var jsonToken = handler.ReadJwtToken(token);

            // 使用 JWT service 驗證 token
            var principal = _jwtService.ValidateToken(token);

            return Ok(new
            {
                success = true,
                message = "Token parsed successfully",
                header = jsonToken.Header,
                payload = jsonToken.Payload,
                claims = jsonToken.Claims.ToDictionary(c => c.Type, c => c.Value),
                isValid = principal != null,
                validationResult = principal != null ? "Valid" : "Invalid",
                issuer = jsonToken.Issuer,
                audiences = jsonToken.Audiences,
                validFrom = jsonToken.ValidFrom,
                validTo = jsonToken.ValidTo,
                isExpired = jsonToken.ValidTo < DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing token");
            return BadRequest(new 
            { 
                message = "Error parsing token", 
                error = ex.Message,
                stackTrace = ex.StackTrace
            });
        }
    }

    /// <summary>
    /// 測試手動驗證 Authorization header
    /// </summary>
    [HttpGet("check-auth-header")]
    public IActionResult CheckAuthHeader()
    {
        try
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            
            if (string.IsNullOrWhiteSpace(authHeader))
            {
                return Ok(new
                {
                    success = false,
                    message = "No Authorization header found",
                    headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString())
                });
            }

            var token = authHeader.StartsWith("Bearer ") 
                ? authHeader.Substring(7) 
                : authHeader;

            // 嘗試用 JWT service 驗證
            var principal = _jwtService.ValidateToken(token);

            return Ok(new
            {
                success = true,
                message = "Authorization header found",
                authHeader = authHeader,
                tokenPreview = token.Length > 50 ? token.Substring(0, 50) + "..." : token,
                tokenLength = token.Length,
                isValidToken = principal != null,
                principalClaims = principal?.Claims?.ToDictionary(c => c.Type, c => c.Value)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking auth header");
            return StatusCode(500, new { message = "Internal server error", error = ex.Message });
        }
    }

    /// <summary>
    /// 檢查 JWT 設定
    /// </summary>
    [HttpGet("jwt-config")]
    public IActionResult CheckJwtConfig()
    {
        try
        {
            var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            var jwtSettings = config.GetSection("JwtSettings");

            return Ok(new
            {
                success = true,
                message = "JWT configuration",
                issuer = jwtSettings["Issuer"],
                audience = jwtSettings["Audience"],
                hasSecretKey = !string.IsNullOrWhiteSpace(jwtSettings["SecretKey"]),
                secretKeyLength = jwtSettings["SecretKey"]?.Length ?? 0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking JWT config");
            return StatusCode(500, new { message = "Internal server error", error = ex.Message });
        }
    }

    /// <summary>
    /// 生成測試用的 JWT token
    /// </summary>
    [HttpGet("generate-token")]
    public IActionResult GenerateTestToken()
    {
        try
        {
            // 創建一個測試用戶
            var testUser = new MatchPlatformApi.Models.User
            {
                Id = 1,
                LineId = "test-line-id",
                Name = "Test User",
                Email = "test@example.com",
                Phone = "0912345678"
            };

            var token = _jwtService.GenerateToken(testUser);
            
            _logger.LogInformation("Generated test token: {Token}", token);
            
            return Ok(new
            {
                success = true,
                token = token,
                user = new {
                    id = testUser.Id,
                    lineId = testUser.LineId,
                    name = testUser.Name,
                    email = testUser.Email,
                    phone = testUser.Phone
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating test token");
            return StatusCode(500, new { message = "Internal server error", error = ex.Message });
        }
    }

    /// <summary>
    /// 測試用的 LINE 登入 - 不需要真實的 LINE token
    /// </summary>
    [HttpPost("mock-line-login")]
    public async Task<IActionResult> MockLineLogin()
    {
        try
        {
            // 模擬一個 LINE 用戶
            var mockLineProfile = new
            {
                UserId = "mock-line-user-id",
                DisplayName = "Mock User",
                PictureUrl = "https://example.com/avatar.jpg"
            };

            // 檢查是否有現有用戶
            var existingUser = await HttpContext.RequestServices.GetRequiredService<MatchPlatformApi.Data.AppDbContext>()
                .Users.FirstOrDefaultAsync(u => u.LineId == mockLineProfile.UserId);

            MatchPlatformApi.Models.User user;

            if (existingUser == null)
            {
                // 創建新用戶
                user = new MatchPlatformApi.Models.User
                {
                    LineId = mockLineProfile.UserId,
                    Name = "Mock Test User",
                    Email = "mock@test.com",
                    Phone = "0987654321",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var context = HttpContext.RequestServices.GetRequiredService<MatchPlatformApi.Data.AppDbContext>();
                context.Users.Add(user);
                await context.SaveChangesAsync();
            }
            else
            {
                user = existingUser;
            }

            // 生成 JWT token
            var token = _jwtService.GenerateToken(user);

            _logger.LogInformation("Mock LINE login successful for user: {UserId}", user.Id);

            return Ok(new
            {
                success = true,
                message = "Mock LINE login successful",
                data = new
                {
                    token = token,
                    user = new
                    {
                        id = user.Id,
                        lineId = user.LineId,
                        name = user.Name,
                        email = user.Email,
                        phone = user.Phone
                    }
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in mock LINE login");
            return StatusCode(500, new { message = "Internal server error", error = ex.Message });
        }
    }
}

public class TokenTestRequest
{
    public string Token { get; set; } = string.Empty;
}
