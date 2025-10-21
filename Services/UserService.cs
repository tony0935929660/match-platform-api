using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Models;

namespace MatchPlatformApi.Services;

public interface IUserService
{
    Task<UserResponse?> GetUserByIdAsync(int userId);
    Task<UserResponse?> UpdateUserAsync(int userId, UpdateUserRequest request);
}

public class UserService : IUserService
{
    private readonly AppDbContext _context;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext context, ILogger<UserService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<UserResponse?> GetUserByIdAsync(int userId)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
                return null;

            return new UserResponse(
                user.Id,
                user.LineId,
                user.Nickname,
                user.Name,
                user.Phone,
                user.Email,
                user.CreatedAt,
                user.UpdatedAt
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user by ID: {UserId}", userId);
            return null;
        }
    }

    public async Task<UserResponse?> UpdateUserAsync(int userId, UpdateUserRequest request)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
                return null;

            if (!string.IsNullOrEmpty(request.Nickname))
                user.Nickname = request.Nickname;
            
            if (request.Name != null)
                user.Name = request.Name;
            
            if (request.Phone != null)
                user.Phone = request.Phone;
            
            if (request.Email != null)
                user.Email = request.Email;

            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("User profile updated: {UserId}", userId);

            return new UserResponse(
                user.Id,
                user.LineId,
                user.Nickname,
                user.Name,
                user.Phone,
                user.Email,
                user.CreatedAt,
                user.UpdatedAt
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user: {UserId}", userId);
            return null;
        }
    }
}
