using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Models;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Data;
using MatchPlatformApi.Helpers;

namespace MatchPlatformApi.Services;

public interface IAuthService
{
    Task<AuthResponse?> LoginWithLineAsync(string accessToken);
    Task<AuthResponse?> TestLoginAsync(int? userId, string? lineId);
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
                // 生成唯一的 8 碼 PublicId
                var publicId = await PublicIdGenerator.GenerateUniqueAsync(
                    async (id) => await _context.Users.AnyAsync(u => u.PublicId == id),
                    length: 8
                );

                user = new User
                {
                    LineId = lineProfile.UserId,
                    LineName = lineProfile.DisplayName,  // LINE 顯示名稱
                    Name = lineProfile.DisplayName,      // 初始設定為 LINE 顯示名稱，用戶可後續修改
                    PublicId = publicId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Auto-registered new user with LINE ID: {LineId}, PublicId: {PublicId}", 
                    lineProfile.UserId, publicId);
            }
            else
            {
                existingUser.UpdatedAt = DateTime.UtcNow;
                
                await _context.SaveChangesAsync();
                user = existingUser;

                _logger.LogInformation("User logged in with LINE ID: {LineId}", lineProfile.UserId);
            }

            // 查詢關聯的merchant資料
            var merchant = await _context.Merchants
                .FirstOrDefaultAsync(m => m.UserId == user.Id);

            MerchantDto? merchantDto = null;
            if (merchant != null)
            {
                merchantDto = new MerchantDto
                {
                    Id = merchant.Id,
                    UserId = merchant.UserId,
                    BusinessName = merchant.BusinessName,
                    Address = merchant.Address,
                    Phone = merchant.Phone,
                    StoreImage = merchant.StoreImage,
                    Status = merchant.Status,
                    ReviewNote = merchant.ReviewNote,
                    CreatedAt = merchant.CreatedAt,
                    UpdatedAt = merchant.UpdatedAt
                };
            }

            var token = _jwtService.GenerateToken(user);

            return new AuthResponse(token, user, merchantDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during LINE login process");
            return null;
        }
    }

    public async Task<AuthResponse?> TestLoginAsync(int? userId, string? lineId)
    {
        try
        {
            User? user = null;

            // 根據 UserId 或 LineId 查詢用戶
            if (userId.HasValue)
            {
                user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(lineId))
            {
                user = await _context.Users.FirstOrDefaultAsync(u => u.LineId == lineId);
            }

            if (user == null)
            {
                _logger.LogWarning("Test login failed: User not found (UserId: {UserId}, LineId: {LineId})", userId, lineId);
                return null;
            }

            // 更新登入時間
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // 查詢關聯的merchant資料
            var merchant = await _context.Merchants
                .FirstOrDefaultAsync(m => m.UserId == user.Id);

            MerchantDto? merchantDto = null;
            if (merchant != null)
            {
                merchantDto = new MerchantDto
                {
                    Id = merchant.Id,
                    UserId = merchant.UserId,
                    BusinessName = merchant.BusinessName,
                    Address = merchant.Address,
                    Phone = merchant.Phone,
                    StoreImage = merchant.StoreImage,
                    Status = merchant.Status,
                    ReviewNote = merchant.ReviewNote,
                    CreatedAt = merchant.CreatedAt,
                    UpdatedAt = merchant.UpdatedAt
                };
            }

            var token = _jwtService.GenerateToken(user);

            _logger.LogInformation("Test login successful for user: {UserId} ({Name})", user.Id, user.Name ?? user.LineName);

            return new AuthResponse(token, user, merchantDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during test login process");
            return null;
        }
    }
}
