using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Models;
using MatchPlatformApi.Extensions;

namespace MatchPlatformApi.Services;

public interface IUserService
{
    Task<UserResponse?> GetUserByIdAsync(int userId);
    Task<UserResponse?> UpdateUserAsync(int userId, UpdateUserRequest request);
    Task<UserResponse?> UpdateUserByAdminAsync(int userId, UpdateUserAdminRequest request);
    Task<IEnumerable<UserResponse>> GetAllUsersAsync();
    Task<bool> IsUserAdminAsync(int userId);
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
                user.LineName,  // LINE 顯示名稱
                user.Name,      // 用戶自定義名稱
                user.Phone,
                user.Email,
                user.IsAdmin,
                user.CreatedAt.ToTaipeiTime(),
                user.UpdatedAt.ToTaipeiTime()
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
                user.LineName,  // LINE 顯示名稱
                user.Name,      // 用戶自定義名稱
                user.Phone,
                user.Email,
                user.IsAdmin,
                user.CreatedAt.ToTaipeiTime(),
                user.UpdatedAt.ToTaipeiTime()
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user: {UserId}", userId);
            return null;
        }
    }

    public async Task<UserResponse?> UpdateUserByAdminAsync(int userId, UpdateUserAdminRequest request)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
                return null;

            if (request.Name != null)
                user.Name = request.Name;
            
            if (request.Phone != null)
                user.Phone = request.Phone;
            
            if (request.Email != null)
                user.Email = request.Email;

            if (request.IsAdmin.HasValue)
                user.IsAdmin = request.IsAdmin.Value;

            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("User profile updated by admin: {UserId}", userId);

            return new UserResponse(
                user.Id,
                user.LineId,
                user.LineName,  // LINE 顯示名稱
                user.Name,      // 用戶自定義名稱
                user.Phone,
                user.Email,
                user.IsAdmin,
                user.CreatedAt.ToTaipeiTime(),
                user.UpdatedAt.ToTaipeiTime()
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user by admin: {UserId}", userId);
            return null;
        }
    }

    public async Task<IEnumerable<UserResponse>> GetAllUsersAsync()
    {
        try
        {
            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return users.Select(user => new UserResponse(
                user.Id,
                user.LineId,
                user.LineName,  // LINE 顯示名稱
                user.Name,      // 用戶自定義名稱
                user.Phone,
                user.Email,
                user.IsAdmin,
                user.CreatedAt,
                user.UpdatedAt
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all users");
            return new List<UserResponse>();
        }
    }

    public async Task<bool> IsUserAdminAsync(int userId)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            return user?.IsAdmin ?? false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if user is admin: {UserId}", userId);
            return false;
        }
    }
}
