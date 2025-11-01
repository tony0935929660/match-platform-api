using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MatchPlatformApi.Services;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Attributes;
using System.Security.Claims;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/merchants")]
[Authorize]
public class MerchantController : ControllerBase
{
    private readonly IMerchantService _merchantService;

    public MerchantController(IMerchantService merchantService)
    {
        _merchantService = merchantService;
    }

    /// <summary>
    /// 使用者申請成為商家
    /// </summary>
    [HttpPost("apply")]
    public async Task<ActionResult<MerchantDto>> ApplyMerchant([FromBody] ApplyMerchantDto applyMerchantDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized(new { message = "無法取得用戶資訊" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var merchant = await _merchantService.ApplyMerchantAsync(userId.Value, applyMerchantDto);
            return Ok(new
            {
                success = true,
                message = "商家申請已成功提交，請等待管理員審核",
                data = merchant
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "提交商家申請時發生錯誤", error = ex.Message });
        }
    }

    /// <summary>
    /// 管理員審核商家申請 (核准/拒絕)
    /// </summary>
    [HttpPut("{id}/review")]
    [AdminRequired]
    public async Task<ActionResult<MerchantDto>> ReviewMerchant(int id, [FromBody] ReviewMerchantDto reviewMerchantDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var merchant = await _merchantService.ReviewMerchantAsync(id, reviewMerchantDto);
            if (merchant == null)
            {
                return NotFound(new { message = "找不到指定的商家申請" });
            }

            var statusText = reviewMerchantDto.Status switch
            {
                Enums.MerchantStatus.Approved => "核准",
                Enums.MerchantStatus.Rejected => "拒絕",
                _ => "更新"
            };

            return Ok(new
            {
                success = true,
                message = $"商家申請已{statusText}",
                data = merchant
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "審核商家申請時發生錯誤", error = ex.Message });
        }
    }

    /// <summary>
    /// 取得所有商家申請列表 (僅限管理員)
    /// </summary>
    [HttpGet]
    [AdminRequired]
    public async Task<ActionResult<IEnumerable<MerchantDto>>> GetAllMerchants()
    {
        try
        {
            var merchants = await _merchantService.GetAllMerchantsAsync();
            return Ok(new
            {
                success = true,
                data = merchants
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "取得商家列表時發生錯誤", error = ex.Message });
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(userIdClaim, out int userId))
        {
            return userId;
        }
        return null;
    }
}
