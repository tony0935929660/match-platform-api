using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Models;
using MatchPlatformApi.Enums;
using MatchPlatformApi.Helpers;
using MatchPlatformApi.Extensions;
using System.Security.Claims;
using System.ComponentModel;
using System.Reflection;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/groups/{groupId}/payments")]
[Authorize]
[Produces("application/json")]
public class GroupPaymentController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<GroupPaymentController> _logger;

    public GroupPaymentController(AppDbContext context, ILogger<GroupPaymentController> logger)
    {
        _context = context;
        _logger = logger;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid token");
        }
        return userId;
    }

    private async Task<bool> IsGroupAdminAsync(int groupId, int userId)
    {
        return await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == groupId && gm.UserId == userId && gm.Role == GroupRole.Admin);
    }

    private static string? GetEnumDescription(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field == null) return null;

        var attribute = field.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description;
    }

    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreatePaymentRecord(int groupId, [FromBody] CreateGroupPaymentRequest request)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsGroupAdminAsync(groupId, currentUserId))
            {
                return StatusCode(403, new { message = "只有球團管理員可以建立收款紀錄" });
            }

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到指定的球團" });
            }

            var user = await _context.Users.FindAsync(request.UserId);
            if (user == null)
            {
                return NotFound(new { message = "找不到指定的使用者" });
            }

            var isMember = await _context.GroupMembers
                .AnyAsync(gm => gm.GroupId == groupId && gm.UserId == request.UserId);
            if (!isMember)
            {
                return BadRequest(new { message = "該使用者不是球團成員" });
            }

            var paymentRecord = new GroupPaymentRecord
            {
                GroupId = groupId,
                UserId = request.UserId,
                PaymentType = request.PaymentType,
                Amount = request.Amount,
                Remark = request.Remark,
                PaymentDate = TimeZoneHelper.ConvertToUtc(request.PaymentDate),  // 前端傳來台北時間，轉為 UTC
                StartDate = request.StartDate.HasValue ? TimeZoneHelper.ConvertToUtc(request.StartDate.Value) : null,
                EndDate = request.EndDate.HasValue ? TimeZoneHelper.ConvertToUtc(request.EndDate.Value) : null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.GroupPaymentRecords.Add(paymentRecord);
            await _context.SaveChangesAsync();

            var response = new GroupPaymentResponse
            {
                Id = paymentRecord.Id,
                GroupId = paymentRecord.GroupId,
                GroupName = group.Name,
                UserId = paymentRecord.UserId,
                UserName = user.Name ?? string.Empty,
                UserLineName = user.LineName,
                PaymentType = paymentRecord.PaymentType,
                PaymentTypeDisplay = GetEnumDescription(paymentRecord.PaymentType) ?? paymentRecord.PaymentType.ToString(),
                Amount = paymentRecord.Amount,
                Remark = paymentRecord.Remark,
                PaymentDate = paymentRecord.PaymentDate?.ToTaipeiTime(),
                StartDate = paymentRecord.StartDate?.ToTaipeiTime(),
                EndDate = paymentRecord.EndDate?.ToTaipeiTime(),
                CreatedAt = paymentRecord.CreatedAt.ToTaipeiTime(),
                UpdatedAt = paymentRecord.UpdatedAt.ToTaipeiTime()
            };

            return CreatedAtAction(nameof(GetPaymentRecord), new { groupId, id = paymentRecord.Id }, new
            {
                success = true,
                message = "收款紀錄建立成功",
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payment record for group {GroupId}", groupId);
            return StatusCode(500, new { message = "建立收款紀錄時發生錯誤" });
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPaymentRecords(int groupId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsGroupAdminAsync(groupId, currentUserId))
            {
                return StatusCode(403, new { message = "只有球團管理員可以查看所有收款紀錄" });
            }

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到指定的球團" });
            }

            var records = await _context.GroupPaymentRecords
                .Include(gpr => gpr.User)
                .Where(gpr => gpr.GroupId == groupId)
                .OrderByDescending(gpr => gpr.PaymentDate)
                .ToListAsync();

            var response = records.Select(r => new GroupPaymentListResponse
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = r.User?.Name ?? string.Empty,
                PaymentType = r.PaymentType,
                PaymentTypeDisplay = GetEnumDescription(r.PaymentType) ?? r.PaymentType.ToString(),
                Amount = r.Amount,
                PaymentDate = r.PaymentDate,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                IsPaid = r.IsPaid
            }).ToList();

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment records for group {GroupId}", groupId);
            return StatusCode(500, new { message = "取得收款紀錄時發生錯誤" });
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPaymentRecord(int groupId, int id)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            var record = await _context.GroupPaymentRecords
                .Include(gpr => gpr.Group)
                .Include(gpr => gpr.User)
                .FirstOrDefaultAsync(gpr => gpr.Id == id && gpr.GroupId == groupId);

            if (record == null)
            {
                return NotFound(new { message = "找不到指定的收款紀錄" });
            }

            var isAdmin = await IsGroupAdminAsync(groupId, currentUserId);
            if (!isAdmin && record.UserId != currentUserId)
            {
                return StatusCode(403, new { message = "您沒有權限查看此收款紀錄" });
            }

            var response = new GroupPaymentResponse
            {
                Id = record.Id,
                GroupId = record.GroupId,
                GroupName = record.Group?.Name ?? string.Empty,
                UserId = record.UserId,
                UserName = record.User?.Name ?? string.Empty,
                UserLineName = record.User?.LineName,
                PaymentType = record.PaymentType,
                PaymentTypeDisplay = GetEnumDescription(record.PaymentType) ?? record.PaymentType.ToString(),
                Amount = record.Amount,
                Remark = record.Remark,
                PaymentDate = record.PaymentDate?.ToTaipeiTime(),
                StartDate = record.StartDate?.ToTaipeiTime(),
                EndDate = record.EndDate?.ToTaipeiTime(),
                CreatedAt = record.CreatedAt.ToTaipeiTime(),
                UpdatedAt = record.UpdatedAt.ToTaipeiTime()
            };

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment record {Id} for group {GroupId}", id, groupId);
            return StatusCode(500, new { message = "取得收款紀錄時發生錯誤" });
        }
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdatePaymentRecord(int groupId, int id, [FromBody] UpdateGroupPaymentRequest request)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsGroupAdminAsync(groupId, currentUserId))
            {
                return StatusCode(403, new { message = "只有球團管理員可以更新收款紀錄" });
            }

            var record = await _context.GroupPaymentRecords
                .Include(gpr => gpr.Group)
                .Include(gpr => gpr.User)
                .FirstOrDefaultAsync(gpr => gpr.Id == id && gpr.GroupId == groupId);

            if (record == null)
            {
                return NotFound(new { message = "找不到指定的收款紀錄" });
            }

            record.PaymentType = request.PaymentType;
            record.Amount = request.Amount;
            record.Remark = request.Remark;
            record.PaymentDate = TimeZoneHelper.ConvertToUtc(request.PaymentDate);  // 前端傳來台北時間，轉為 UTC
            record.StartDate = request.StartDate.HasValue ? TimeZoneHelper.ConvertToUtc(request.StartDate.Value) : null;
            record.EndDate = request.EndDate.HasValue ? TimeZoneHelper.ConvertToUtc(request.EndDate.Value) : null;
            record.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var response = new GroupPaymentResponse
            {
                Id = record.Id,
                GroupId = record.GroupId,
                GroupName = record.Group?.Name ?? string.Empty,
                UserId = record.UserId,
                UserName = record.User?.Name ?? string.Empty,
                UserLineName = record.User?.LineName,
                PaymentType = record.PaymentType,
                PaymentTypeDisplay = GetEnumDescription(record.PaymentType) ?? record.PaymentType.ToString(),
                Amount = record.Amount,
                Remark = record.Remark,
                PaymentDate = record.PaymentDate?.ToTaipeiTime(),
                StartDate = record.StartDate?.ToTaipeiTime(),
                EndDate = record.EndDate?.ToTaipeiTime(),
                CreatedAt = record.CreatedAt.ToTaipeiTime(),
                UpdatedAt = record.UpdatedAt.ToTaipeiTime()
            };

            return Ok(new
            {
                success = true,
                message = "收款紀錄更新成功",
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating payment record {Id} for group {GroupId}", id, groupId);
            return StatusCode(500, new { message = "更新收款紀錄時發生錯誤" });
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeletePaymentRecord(int groupId, int id)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsGroupAdminAsync(groupId, currentUserId))
            {
                return StatusCode(403, new { message = "只有球團管理員可以刪除收款紀錄" });
            }

            var record = await _context.GroupPaymentRecords
                .FirstOrDefaultAsync(gpr => gpr.Id == id && gpr.GroupId == groupId);

            if (record == null)
            {
                return NotFound(new { message = "找不到指定的收款紀錄" });
            }

            _context.GroupPaymentRecords.Remove(record);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "收款紀錄刪除成功"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting payment record {Id} for group {GroupId}", id, groupId);
            return StatusCode(500, new { message = "刪除收款紀錄時發生錯誤" });
        }
    }

    [HttpGet("user/{userId}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetUserPaymentRecords(int groupId, int userId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            var isAdmin = await IsGroupAdminAsync(groupId, currentUserId);
            if (!isAdmin && currentUserId != userId)
            {
                return StatusCode(403, new { message = "您沒有權限查看此使用者的收款紀錄" });
            }

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到指定的球團" });
            }

            var records = await _context.GroupPaymentRecords
                .Include(gpr => gpr.User)
                .Where(gpr => gpr.GroupId == groupId && gpr.UserId == userId)
                .OrderByDescending(gpr => gpr.PaymentDate)
                .ToListAsync();

            var response = records.Select(r => new GroupPaymentListResponse
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = r.User?.Name ?? string.Empty,
                PaymentType = r.PaymentType,
                PaymentTypeDisplay = GetEnumDescription(r.PaymentType) ?? r.PaymentType.ToString(),
                Amount = r.Amount,
                PaymentDate = r.PaymentDate,
                StartDate = r.StartDate,
                EndDate = r.EndDate
            }).ToList();

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment records for user {UserId} in group {GroupId}", userId, groupId);
            return StatusCode(500, new { message = "取得收款紀錄時發生錯誤" });
        }
    }

    [HttpPost("{id}/confirm")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmPaymentRecord(int groupId, int id)
    {
        var currentUserId = GetCurrentUserId();
        // 僅管理員可操作
        if (!await IsGroupAdminAsync(groupId, currentUserId))
        {
            return StatusCode(403, new { message = "只有球團管理員可以確認收款紀錄" });
        }
        var record = await _context.GroupPaymentRecords
            .FirstOrDefaultAsync(r => r.GroupId == groupId && r.Id == id && !r.IsPaid);
        if (record == null)
        {
            return NotFound(new { message = "找不到未繳費的收款紀錄" });
        }
        record.IsPaid = true;
        record.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Ok(new { success = true, message = "收款紀錄已確認為已繳費" });
    }
}
