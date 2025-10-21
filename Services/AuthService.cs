using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Models;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Data;

namespace MatchPlatformApi.Services;

public interface IAuthService
{
    Task<AuthResponse?> LoginWithLineAsync(string accessToken);
}

public class AuthService : IAuthService
{
    private readonly ILineService _lineService;
    private readonly IJwtService _jwtService;
    private readonly AppDbContext _context;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        ILineService lineService,
        IJwtService jwtService,
        AppDbContext context,
        ILogger<AuthService> logger)
    {
        _lineService = lineService;
        _jwtService = jwtService;
        _context = context;
        _logger = logger;
    }

    public async Task<AuthResponse?> LoginWithLineAsync(string accessToken)
    {
        try
        {
            var lineProfile = await _lineService.GetUserProfileAsync(accessToken);
            if (lineProfile == null)
            {
                _logger.LogWarning("Failed to get LINE user profile for access token");
                return null;
            }

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.LineId == lineProfile.UserId);

            User user;

            if (existingUser == null)
            {
                user = new User
                {
                    LineId = lineProfile.UserId,
                    Nickname = lineProfile.DisplayName,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Auto-registered new user with LINE ID: {LineId}", lineProfile.UserId);
            }
            else
            {
                existingUser.Nickname = lineProfile.DisplayName;
                existingUser.UpdatedAt = DateTime.UtcNow;
                
                await _context.SaveChangesAsync();
                user = existingUser;

                _logger.LogInformation("User logged in with LINE ID: {LineId}", lineProfile.UserId);
            }

            var token = _jwtService.GenerateToken(user);

            return new AuthResponse(token, user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during LINE login process");
            return null;
        }
    }
}
