using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Enums;
using System.Security.Claims;
using System.ComponentModel;
using System.Reflection;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/my-payments")]
[Authorize]
[Produces("application/json")]
public class MyPaymentController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<MyPaymentController> _logger;

    public MyPaymentController(AppDbContext context, ILogger<MyPaymentController> logger)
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

    private static string? GetEnumDescription(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field == null) return null;

        var attribute = field.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description;
    }

    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyPaymentRecords()
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            var records = await _context.GroupPaymentRecords
                .Include(gpr => gpr.Group)
                .Where(gpr => gpr.UserId == currentUserId)
                .OrderByDescending(gpr => gpr.PaymentDate)
                .ToListAsync();

            var response = records.Select(r => new
            {
                Id = r.Id,
                GroupId = r.GroupId,
                GroupName = r.Group?.Name ?? string.Empty,
                PaymentType = r.PaymentType,
                PaymentTypeDisplay = GetEnumDescription(r.PaymentType) ?? r.PaymentType.ToString(),
                Amount = r.Amount,
                Remark = r.Remark,
                PaymentDate = r.PaymentDate,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                CreatedAt = r.CreatedAt
            }).ToList();

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting my payment records");
            return StatusCode(500, new { message = "取得收款紀錄時發生錯誤" });
        }
    }
}
