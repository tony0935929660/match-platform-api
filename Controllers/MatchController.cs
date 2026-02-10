using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Services;
using MatchPlatformApi.Enums;
using System.Security.Claims;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/matches")]
[Produces("application/json")]
public class MatchController : ControllerBase
{
    private readonly IMatchService _matchService;
    private readonly ILogger<MatchController> _logger;

    public MatchController(IMatchService matchService, ILogger<MatchController> logger)
    {
        _matchService = matchService;
        _logger = logger;
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateMatch([FromBody] CreateMatchRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { message = "輸入資料不正確，請檢查必填欄位" });
        }

        if (request.DateTime <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "揪團時間必須是未來時間" });
        }

        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "登入憑證無效，請重新登入" });
            }

            var result = await _matchService.CreateMatchAsync(request, userId);
            
            if (result == null)
            {
                return StatusCode(500, new { message = "建立揪團失敗，請稍後再試" });
            }

            return Ok(new
            {
                success = true,
                message = "Match created successfully",
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating match");
            return StatusCode(500, new { message = "系統發生錯誤，建立揪團失敗" });
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMatch(int id)
    {
        try
        {
            // 獲取當前用戶ID（如果有的話）
            int? currentUserId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdClaim, out var userId))
                {
                    currentUserId = userId;
                }
            }

            var result = await _matchService.GetMatchByIdAsync(id, currentUserId);
            
            if (result == null)
            {
                return NotFound(new { message = "Match not found" });
            }

            return Ok(new
            {
                success = true,
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting match: {MatchId}", id);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMatches(
        [FromQuery] Area? area = null,
        [FromQuery] DateTime? date = null,
        [FromQuery] string? participationStatus = null, // "joined", "not-joined", null (all)
        [FromQuery] string? keyword = null,
        [FromQuery] Sport? sport = null,
        [FromQuery] int? groupId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        pageSize = Math.Min(pageSize, 50);
        pageNumber = Math.Max(pageNumber, 1);

        try
        {
            // 獲取當前用戶ID（如果有的話）
            int currentUserId = 0;
            if (User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdClaim, out var userId))
                {
                    currentUserId = userId;
                }
            }

            var result = await _matchService.GetMatchesAsync(area, date, participationStatus, keyword, sport, groupId, currentUserId, pageNumber, pageSize);
            
            // 如果服務返回 null，表示權限驗證失敗
            if (result == null)
            {
                return StatusCode(403, new { message = "您不是此球團的成員，無法查看該球團的揪團" });
            }

            return Ok(new
            {
                success = true,
                data = result,
                pagination = new
                {
                    pageNumber,
                    pageSize,
                    filters = new
                    {
                        area,
                        date = date?.ToString("yyyy-MM-dd"),
                        participationStatus,
                        keyword,
                        sport,
                        groupId
                    }
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting matches list");
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMatch(int id, [FromBody] UpdateMatchRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { message = "Invalid request data", errors = ModelState });
        }

        if (request.DateTime.HasValue && request.DateTime.Value <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Match date/time must be in the future" });
        }

        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            var result = await _matchService.UpdateMatchAsync(id, request, userId);
            
            if (result == null)
            {
                var existingMatch = await _matchService.GetMatchByIdAsync(id);
                if (existingMatch == null)
                {
                    return NotFound(new { message = "Match not found" });
                }
                
                return Forbid("Only the match host can update this match");
            }

            return Ok(new
            {
                success = true,
                message = "Match updated successfully",
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating match: {MatchId}", id);
            return StatusCode(500, new { message = "Internal server error occurred while updating match" });
        }
    }

    [HttpDelete("{id}")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMatch(int id)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            var result = await _matchService.DeleteMatchAsync(id, userId);
            
            if (!result)
            {
                var existingMatch = await _matchService.GetMatchByIdAsync(id);
                if (existingMatch == null)
                {
                    return NotFound(new { message = "Match not found" });
                }
                
                return Forbid("Only the match host can delete this match");
            }

            return Ok(new
            {
                success = true,
                message = "Match deleted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting match: {MatchId}", id);
            return StatusCode(500, new { message = "Internal server error occurred while deleting match" });
        }
    }

    [HttpPost("{id}/join")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> JoinMatch(int id)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            var result = await _matchService.JoinMatchAsync(id, userId);
            
            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new
            {
                success = true,
                message = result.Message,
                data = new
                {
                    role = result.Role.ToString(),
                    currentParticipants = result.CurrentParticipants,
                    requiredPeople = result.RequiredPeople,
                    isWaitlisted = result.Role == Role.Alternative
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining match: {MatchId}", id);
            return StatusCode(500, new { message = "Internal server error occurred while joining match" });
        }
    }

    [HttpPost("{id}/leave")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LeaveMatch(int id)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            var result = await _matchService.LeaveMatchAsync(id, userId);
            
            if (!result)
            {
                return BadRequest(new { message = "Unable to leave match. You may not be a participant, the match may have expired, or you may be the host." });
            }

            return Ok(new
            {
                success = true,
                message = "Successfully left the match"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leaving match: {MatchId}", id);
            return StatusCode(500, new { message = "Internal server error occurred while leaving match" });
        }
    }

    [HttpGet("{id}/participants")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMatchParticipants(int id)
    {
        try
        {
            var participants = await _matchService.GetMatchParticipantsAsync(id);
            
            return Ok(new
            {
                success = true,
                data = participants.Select(p => new
                {
                    id = p.Id,
                    userId = p.UserId,
                    userName = p.Username,
                    phone = p.Phone,
                    role = p.Role.ToString(),
                    createdAt = p.CreatedAt
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting participants for match: {MatchId}", id);
            return StatusCode(500, new { message = "Internal server error occurred while getting participants" });
        }
    }

    [HttpPost("{id}/unpaid")]
    [Authorize]
    public async Task<IActionResult> CreateUnpaidRecords(int id)
    {
        var userId = GetCurrentUserId();
        // 取得 match
        var match = await _matchService.GetMatchByIdAsync(id);
        if (match == null || match.GroupId == null)
            return NotFound(new { message = "找不到指定賽事或賽事未屬於球團" });

        // 管理員驗證
        var isAdmin = await _matchService.IsGroupAdminAsync(match.GroupId.Value, userId);
        if (!isAdmin)
            return StatusCode(403, new { message = "只有球團管理員可以建立未繳費紀錄" });

        var count = await _matchService.CreateUnpaidRecordsAsync(id);
        return Ok(new { success = true, count });
    }

    [HttpGet("{id}/score-records")]
    [ProducesResponseType(typeof(List<ScoreRecordResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScoreRecords(int id)
    {
        var records = await _matchService.GetScoreRecordsByMatchIdAsync(id);
        return Ok(records);
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid token");
        }
        return userId;
    }
}
