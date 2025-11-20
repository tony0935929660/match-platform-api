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
}
