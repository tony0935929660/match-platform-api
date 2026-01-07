using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.Models;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Enums;
using MatchPlatformApi.Extensions;

namespace MatchPlatformApi.Services;

public interface IMerchantService
{
    Task<MerchantDto> ApplyMerchantAsync(int userId, ApplyMerchantDto applyMerchantDto);
    Task<MerchantDto?> ReviewMerchantAsync(int merchantId, ReviewMerchantDto reviewMerchantDto);
    Task<IEnumerable<MerchantDto>> GetAllMerchantsAsync();
}

public class MerchantService : IMerchantService
{
    private readonly AppDbContext _context;

    public MerchantService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<MerchantDto> ApplyMerchantAsync(int userId, ApplyMerchantDto applyMerchantDto)
    {
        // 檢查用戶是否已經有商家申請
        var existingMerchant = await _context.Merchants
            .FirstOrDefaultAsync(m => m.UserId == userId);

        if (existingMerchant != null)
        {
            throw new InvalidOperationException("您已經提交過商家申請");
        }

        // 檢查用戶是否存在
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            throw new ArgumentException("用戶不存在", nameof(userId));
        }

        var merchant = new Merchant
        {
            UserId = userId,
            BusinessName = applyMerchantDto.BusinessName,
            Address = applyMerchantDto.Address,
            Phone = applyMerchantDto.Phone,
            StoreImage = applyMerchantDto.StoreImage,
            Status = MerchantStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Merchants.Add(merchant);
        await _context.SaveChangesAsync();

        // 重新查詢以包含關聯資料
        var createdMerchant = await _context.Merchants
            .Include(m => m.User)
            .FirstAsync(m => m.Id == merchant.Id);

        return MapToMerchantDto(createdMerchant);
    }

    public async Task<MerchantDto?> ReviewMerchantAsync(int merchantId, ReviewMerchantDto reviewMerchantDto)
    {
        var merchant = await _context.Merchants
            .Include(m => m.User)
            .FirstOrDefaultAsync(m => m.Id == merchantId);

        if (merchant == null)
            return null;

        merchant.Status = reviewMerchantDto.Status;
        merchant.ReviewNote = reviewMerchantDto.ReviewNote;
        merchant.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToMerchantDto(merchant);
    }

    public async Task<IEnumerable<MerchantDto>> GetAllMerchantsAsync()
    {
        var merchants = await _context.Merchants
            .Include(m => m.User)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        return merchants.Select(MapToMerchantDto);
    }

    private static MerchantDto MapToMerchantDto(Merchant merchant)
    {
        return new MerchantDto
        {
            Id = merchant.Id,
            UserId = merchant.UserId,
            BusinessName = merchant.BusinessName,
            Address = merchant.Address,
            Phone = merchant.Phone,
            StoreImage = merchant.StoreImage,
            Status = merchant.Status,
            ReviewNote = merchant.ReviewNote,
            CreatedAt = merchant.CreatedAt.ToTaipeiTime(),
            UpdatedAt = merchant.UpdatedAt.ToTaipeiTime(),
            UserName = merchant.User?.Name ?? merchant.User?.LineName,  // 優先使用自定義名稱，否則使用 LINE 名稱
            UserEmail = merchant.User?.Email
        };
    }
}
