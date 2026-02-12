using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Models;
using MatchPlatformApi.Extensions;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Services;

public interface IUserService
{
    Task<UserResponse?> GetUserByIdAsync(int userId);
    Task<UserResponse?> UpdateUserAsync(int userId, UpdateUserRequest request);
    Task<UserResponse?> UpdateUserByAdminAsync(int userId, UpdateUserAdminRequest request);
    Task<IEnumerable<UserResponse>> GetAllUsersAsync();
    Task<bool> IsUserAdminAsync(int userId);
    Task<IEnumerable<MatchListResponse>> GetUserMatchesAsync(int userId, Area? area = null, DateTime? date = null, string? keyword = null, Sport? sport = null, int pageNumber = 1, int pageSize = 10);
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

    public async Task<IEnumerable<MatchListResponse>> GetUserMatchesAsync(int userId, Area? area = null, DateTime? date = null, string? keyword = null, Sport? sport = null, int pageNumber = 1, int pageSize = 10)
    {
        try
        {
            _logger.LogInformation(
                "GetUserMatchesAsync called with: userId={UserId}, area={Area}, date={Date}, keyword={Keyword}, sport={Sport}, page={PageNumber}, pageSize={PageSize}",
                userId, area, date, keyword, sport, pageNumber, pageSize);

            var baseQuery = _context.Matches
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .Include(m => m.Group)
                .AsNoTracking()
                .Where(m => m.Participants.Any(p => p.UserId == userId));

            // 地區篩選
            if (area.HasValue)
            {
                baseQuery = baseQuery.Where(m => m.Area == area.Value);
            }

            // 日期篩選
            if (date.HasValue)
            {
                var targetDate = date.Value.Date;
                baseQuery = baseQuery.Where(m => m.DateTime.Date == targetDate);
            }

            // 關鍵字篩選（搜尋 Name 欄位）
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                baseQuery = baseQuery.Where(m => m.Name.Contains(keyword));
            }

            // 運動類型篩選
            if (sport.HasValue)
            {
                baseQuery = baseQuery.Where(m => m.Sport == sport.Value);
            }

            var now = DateTime.UtcNow;

            // 尚未結束的比賽
            var notEndedQuery = baseQuery.Where(m => m.EndDateTime > now);
            // 已結束的比賽
            var endedQuery = baseQuery.Where(m => m.EndDateTime <= now);

            // 先查詢未結束的比賽，依照結束時間由近到遠排序
            var notEndedMatches = await notEndedQuery
                .OrderBy(m => m.EndDateTime)
                .ToListAsync();

            // 再查詢已結束的比賽，依照結束時間由近到遠排序
            var endedMatches = await endedQuery
                .OrderByDescending(m => m.EndDateTime)
                .ToListAsync();

            // 合併，未結束的在前面，已結束的在後面
            var matches = notEndedMatches.Concat(endedMatches)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            _logger.LogInformation("Found {Count} matches for user {UserId}", matches.Count, userId);

            // 映射為 MatchListResponse
            return matches.Select(m => 
            {
                var host = m.Participants.FirstOrDefault(p => p.Role == Enums.Role.Host);
                var participants = m.Participants.Where(p => p.Role == Enums.Role.Participant).ToList();
                Enums.Role? userRole = m.Participants.FirstOrDefault(p => p.UserId == userId)?.Role;
                return new MatchListResponse(
                    m.Id,
                    m.Name,
                    m.Court,
                    m.Area,
                    m.Sport,
                    m.Address,
                    host?.User?.Name ?? host?.User?.LineName ?? "Unknown",
                    participants.Select(p => p.User?.Name ?? p.User?.LineName ?? "Unknown").ToList(),
                    m.MaxGrade,
                    m.MinGrade,
                    m.Price,
                    m.Unit,
                    m.DateTime.ToTaipeiTime(),
                    m.EndDateTime.ToTaipeiTime(),
                    m.Remark,
                    m.RequiredPeople,
                    m.GroupId,
                    m.Group?.Name,
                    m.IsGuestPlayerAllowed,
                    m.GuestPlayerJoinBeforeStartMinutes,
                    m.IsScoreRecordEnabled,
                    userRole
                );
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user matches: {UserId}", userId);
            return Enumerable.Empty<MatchListResponse>();
        }
    }
}
