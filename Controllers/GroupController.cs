using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Models;
using MatchPlatformApi.Enums;
using MatchPlatformApi.Extensions;
using MatchPlatformApi.Helpers;
using System.Security.Claims;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
[Produces("application/json")]
public class GroupController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<GroupController> _logger;

    public GroupController(AppDbContext context, ILogger<GroupController> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Helper Methods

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

    private async Task<GroupRole?> GetUserRoleInGroupAsync(int groupId, int userId)
    {
        var member = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);
        return member?.Role;
    }

    #endregion

    #region Group CRUD

    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateGroup([FromBody] CreateGroupRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            // 生成唯一的 6 碼 PublicId
            var publicId = await PublicIdGenerator.GenerateUniqueAsync(
                async (id) => await _context.Groups.AnyAsync(g => g.PublicId == id),
                length: 6
            );

            // 建立球團
            var group = new Group
            {
                Name = request.Name,
                PublicId = publicId,
                Sport = request.Sport,
                Description = request.Description,
                Court = request.Court,
                Address = request.Address,
                Phone = request.Phone,
                Email = request.Email,
                WebsiteUrl = request.WebsiteUrl
            };

            _context.Groups.Add(group);
            await _context.SaveChangesAsync();

            // 將創建者加入為管理員
            var groupMember = new GroupMember
            {
                GroupId = group.Id,
                UserId = userId,
                Role = GroupRole.Admin
            };

            _context.GroupMembers.Add(groupMember);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Group created: {GroupId}, PublicId: {PublicId} by user {UserId}", 
                group.Id, publicId, userId);

            var response = new GroupResponse
            {
                Id = group.Id,
                Name = group.Name,
                PublicId = group.PublicId,
                Sport = group.Sport,
                Description = group.Description,
                Court = group.Court,
                Address = group.Address,
                Phone = group.Phone,
                Email = group.Email,
                WebsiteUrl = group.WebsiteUrl,
                MemberCount = 1,
                MyRole = GroupRole.Admin,
                CreatedAt = group.CreatedAt.ToTaipeiTime(),
                UpdatedAt = group.UpdatedAt.ToTaipeiTime()
            };

            return CreatedAtAction(nameof(GetGroup), new { id = group.Id }, new
            {
                success = true,
                message = "球團建立成功",
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating group");
            return StatusCode(500, new { message = "建立球團時發生錯誤" });
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllGroups()
    {
        try
        {
            var userId = GetCurrentUserId();

            // 只查詢使用者已加入的球團
            var groups = await _context.GroupMembers
                .Include(gm => gm.Group)
                .Where(gm => gm.UserId == userId && gm.Group != null)
                .Select(gm => new
                {
                    Group = gm.Group!,
                    MemberCount = _context.GroupMembers.Count(m => m.GroupId == gm.GroupId),
                    MyRole = gm.Role
                })
                .ToListAsync();

            var response = groups.Select(g => new GroupListItemResponse
            {
                Id = g.Group.Id,
                Name = g.Group.Name,
                Sport = g.Group.Sport,
                Description = g.Group.Description,
                MemberCount = g.MemberCount,
                MyRole = g.MyRole,
                CreatedAt = g.Group.CreatedAt.ToTaipeiTime()
            }).ToList();

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting groups");
            return StatusCode(500, new { message = "取得球團列表時發生錯誤" });
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetGroup(int id)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(id);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            var memberCount = await _context.GroupMembers.CountAsync(gm => gm.GroupId == id);
            var myRole = await GetUserRoleInGroupAsync(id, userId);

            var response = new GroupResponse
            {
                Id = group.Id,
                Name = group.Name,
                PublicId = group.PublicId,
                Sport = group.Sport,
                Description = group.Description,
                Court = group.Court,
                Address = group.Address,
                Phone = group.Phone,
                Email = group.Email,
                WebsiteUrl = group.WebsiteUrl,
                MemberCount = memberCount,
                MyRole = myRole,
                CreatedAt = group.CreatedAt.ToTaipeiTime(),
                UpdatedAt = group.UpdatedAt.ToTaipeiTime()
            };

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting group {GroupId}", id);
            return StatusCode(500, new { message = "取得球團資訊時發生錯誤" });
        }
    }

    [HttpGet("{groupId}/rank")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetGroupRank(int groupId)
    {
        try
        {
            _ = GetCurrentUserId();

            var group = await _context.Groups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == groupId);

            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            var nowTaipei = TimeZoneHelper.Now;
            var monthStartTaipei = new DateTime(nowTaipei.Year, nowTaipei.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
            var nextMonthStartTaipei = monthStartTaipei.AddMonths(1);
            var monthStartUtc = TimeZoneHelper.ConvertToUtc(monthStartTaipei);
            var nextMonthStartUtc = TimeZoneHelper.ConvertToUtc(nextMonthStartTaipei);

            var scoreRecords = await _context.ScoreRecords
                .AsNoTracking()
                .Where(sr => sr.CreatedAt >= monthStartUtc
                    && sr.CreatedAt < nextMonthStartUtc
                    && sr.Match.GroupId == groupId)
                .Select(sr => new
                {
                    sr.TeamHomeScore,
                    sr.TeamHomePlayers,
                    sr.TeamGuestScore,
                    sr.TeamGuestPlayers
                })
                .ToListAsync();

            var playerStats = new Dictionary<int, (int Wins, int Losses)>();

            foreach (var record in scoreRecords)
            {
                var homePlayers = record.TeamHomePlayers
                    .Distinct()
                    .ToHashSet();
                var guestPlayers = record.TeamGuestPlayers
                    .Distinct()
                    .ToHashSet();

                var overlappingPlayers = homePlayers.Intersect(guestPlayers).ToList();
                foreach (var playerId in overlappingPlayers)
                {
                    homePlayers.Remove(playerId);
                    guestPlayers.Remove(playerId);
                }

                foreach (var playerId in homePlayers.Concat(guestPlayers))
                {
                    if (!playerStats.ContainsKey(playerId))
                    {
                        playerStats[playerId] = (0, 0);
                    }
                }

                if (record.TeamHomeScore == record.TeamGuestScore)
                {
                    continue;
                }

                var winners = record.TeamHomeScore > record.TeamGuestScore ? homePlayers : guestPlayers;
                var losers = record.TeamHomeScore > record.TeamGuestScore ? guestPlayers : homePlayers;

                foreach (var playerId in winners)
                {
                    var stats = playerStats[playerId];
                    playerStats[playerId] = (stats.Wins + 1, stats.Losses);
                }

                foreach (var playerId in losers)
                {
                    var stats = playerStats[playerId];
                    playerStats[playerId] = (stats.Wins, stats.Losses + 1);
                }
            }

            var playerIds = playerStats.Keys.ToList();

            var users = await _context.Users
                .AsNoTracking()
                .Where(u => playerIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    DisplayName = u.Name ?? u.LineName ?? u.LineId,
                    u.PublicId
                })
                .ToDictionaryAsync(u => u.Id);

            var rankings = playerStats
                .Where(entry => users.ContainsKey(entry.Key))
                .Select(entry => new
                {
                    UserId = entry.Key,
                    UserName = users[entry.Key].DisplayName,
                    users[entry.Key].PublicId,
                    entry.Value.Wins,
                    entry.Value.Losses,
                    WinRate = entry.Value.Wins + entry.Value.Losses == 0
                        ? 0d
                        : Math.Round((double)entry.Value.Wins / (entry.Value.Wins + entry.Value.Losses) * 100, 2)
                })
                .OrderByDescending(entry => entry.WinRate)
                .ThenByDescending(entry => entry.Wins)
                .ThenBy(entry => entry.Losses)
                .ThenBy(entry => entry.UserId)
                .Take(10)
                .Select((entry, index) => new GroupRankItemResponse
                {
                    Rank = index + 1,
                    UserId = entry.UserId,
                    UserName = entry.UserName,
                    PublicId = entry.PublicId,
                    Wins = entry.Wins,
                    Losses = entry.Losses,
                    WinRate = entry.WinRate
                })
                .ToList();

            var response = new GroupRankResponse
            {
                GroupId = groupId,
                Year = nowTaipei.Year,
                Month = nowTaipei.Month,
                ScoreRecordCount = scoreRecords.Count,
                Rankings = rankings
            };

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting rank for group {GroupId}", groupId);
            return StatusCode(500, new { message = "取得球團排行榜時發生錯誤" });
        }
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateGroup(int id, [FromBody] UpdateGroupRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(id);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(id, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以更新球團資訊" });
            }

            // 更新球團資訊
            group.Name = request.Name;
            group.Sport = request.Sport;
            group.Description = request.Description;
            group.Court = request.Court;
            group.Address = request.Address;
            group.Phone = request.Phone;
            group.Email = request.Email;
            group.WebsiteUrl = request.WebsiteUrl;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Group {GroupId} updated by user {UserId}", id, userId);

            var memberCount = await _context.GroupMembers.CountAsync(gm => gm.GroupId == id);

            var response = new GroupResponse
            {
                Id = group.Id,
                Name = group.Name,
                PublicId = group.PublicId,
                Sport = group.Sport,
                Description = group.Description,
                Court = group.Court,
                Address = group.Address,
                Phone = group.Phone,
                Email = group.Email,
                WebsiteUrl = group.WebsiteUrl,
                MemberCount = memberCount,
                MyRole = GroupRole.Admin,
                CreatedAt = group.CreatedAt.ToTaipeiTime(),
                UpdatedAt = group.UpdatedAt.ToTaipeiTime()
            };

            return Ok(new
            {
                success = true,
                message = "球團資訊更新成功",
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating group {GroupId}", id);
            return StatusCode(500, new { message = "更新球團資訊時發生錯誤" });
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteGroup(int id)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(id);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(id, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以刪除球團" });
            }

            _context.Groups.Remove(group);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Group {GroupId} deleted by user {UserId}", id, userId);

            return Ok(new
            {
                success = true,
                message = "球團刪除成功"
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting group {GroupId}", id);
            return StatusCode(500, new { message = "刪除球團時發生錯誤" });
        }
    }

    #endregion

    #region Member Management

    [HttpGet("{groupId}/members")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetGroupMembers(int groupId)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            var members = await _context.GroupMembers
                .Where(gm => gm.GroupId == groupId)
                .Include(gm => gm.User)
                .OrderByDescending(gm => gm.Role)
                .ThenBy(gm => gm.JoinedAt)
                .Select(gm => new GroupMemberResponse
                {
                    UserId = gm.UserId,
                    UserName = gm.User!.Name ?? gm.User.LineName ?? "未設定",
                    LineName = gm.User.LineName,
                    Phone = gm.User.Phone,
                    Email = gm.User.Email,
                    Role = gm.Role,
                    JoinedAt = gm.JoinedAt.ToTaipeiTime()
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                data = members
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting members for group {GroupId}", groupId);
            return StatusCode(500, new { message = "取得成員列表時發生錯誤" });
        }
    }

    [HttpPost("{groupId}/members")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> InviteMember(int groupId, [FromBody] InviteMemberRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以邀請成員" });
            }

            // 透過 PublicId 尋找被邀請的使用者
            var invitedUser = await _context.Users
                .FirstOrDefaultAsync(u => u.PublicId == request.UserPublicId);
            if (invitedUser == null)
            {
                return NotFound(new { message = "找不到該使用者，請確認邀請碼是否正確" });
            }

            // 檢查是否已經是成員
            var existingMember = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == invitedUser.Id);
            if (existingMember != null)
            {
                return Conflict(new { message = "該使用者已經是球團成員" });
            }

            // 加入成員（固定為 Member 角色）
            var groupMember = new GroupMember
            {
                GroupId = groupId,
                UserId = invitedUser.Id,
                Role = GroupRole.Member
            };

            _context.GroupMembers.Add(groupMember);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {InvitedUserId} (PublicId: {PublicId}) added to group {GroupId} by user {UserId}", 
                invitedUser.Id, request.UserPublicId, groupId, userId);

            var response = new GroupMemberResponse
            {
                UserId = invitedUser.Id,
                UserName = invitedUser.Name ?? invitedUser.LineName ?? "未設定",
                LineName = invitedUser.LineName,
                Phone = invitedUser.Phone,
                Email = invitedUser.Email,
                Role = groupMember.Role,
                JoinedAt = groupMember.JoinedAt
            };

            return CreatedAtAction(nameof(GetGroupMembers), new { groupId }, new
            {
                success = true,
                message = "成員加入成功",
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inviting member to group {GroupId}", groupId);
            return StatusCode(500, new { message = "邀請成員時發生錯誤" });
        }
    }

    [HttpPut("{groupId}/members/{targetUserId}/role")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateMemberRole(int groupId, int targetUserId, 
        [FromBody] UpdateMemberRoleRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以更改成員角色" });
            }

            // 檢查目標成員是否存在
            var member = await _context.GroupMembers
                .Include(gm => gm.User)
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == targetUserId);
            
            if (member == null)
            {
                return NotFound(new { message = "該使用者不是球團成員" });
            }

            // 更新角色
            member.Role = request.Role;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {TargetUserId} role updated to {Role} in group {GroupId} by user {UserId}", 
                targetUserId, request.Role, groupId, userId);

            var response = new GroupMemberResponse
            {
                UserId = member.UserId,
                UserName = member.User!.Name ?? member.User.LineName ?? "未設定",
                LineName = member.User.LineName,
                Phone = member.User.Phone,
                Email = member.User.Email,
                Role = member.Role,
                JoinedAt = member.JoinedAt
            };

            return Ok(new
            {
                success = true,
                message = "成員角色更新成功",
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating member role in group {GroupId}", groupId);
            return StatusCode(500, new { message = "更新成員角色時發生錯誤" });
        }
    }

    [HttpDelete("{groupId}/members/{targetUserId}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoveMember(int groupId, int targetUserId)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以踢出成員" });
            }

            // 不能踢出自己
            if (targetUserId == userId)
            {
                return BadRequest(new { message = "不能踢出自己，管理員請使用刪除球團功能" });
            }

            // 檢查目標成員是否存在
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == targetUserId);
            
            if (member == null)
            {
                return NotFound(new { message = "該使用者不是球團成員" });
            }

            _context.GroupMembers.Remove(member);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {TargetUserId} removed from group {GroupId} by user {UserId}", 
                targetUserId, groupId, userId);

            return Ok(new
            {
                success = true,
                message = "成員已被移除"
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing member from group {GroupId}", groupId);
            return StatusCode(500, new { message = "移除成員時發生錯誤" });
        }
    }

    [HttpDelete("{groupId}/members/me")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LeaveGroup(int groupId)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為成員
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);
            
            if (member == null)
            {
                return NotFound(new { message = "你不是該球團的成員" });
            }

            // 管理員不能退出，只能刪除球團
            if (member.Role == GroupRole.Admin)
            {
                return StatusCode(403, new { message = "管理員不能退出球團，請使用刪除球團功能" });
            }

            _context.GroupMembers.Remove(member);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} left group {GroupId}", userId, groupId);

            return Ok(new
            {
                success = true,
                message = "已退出球團"
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leaving group {GroupId}", groupId);
            return StatusCode(500, new { message = "退出球團時發生錯誤" });
        }
    }

    #endregion

    #region Invite Link Management

    /// <summary>
    /// 創建邀請連結（管理員）
    /// </summary>
    [HttpPost("{groupId}/invite-links")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateInviteLink(int groupId, [FromBody] CreateInviteLinkRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以創建邀請連結" });
            }

            // 驗證過期時間
            if (request.ExpiresAt <= DateTime.UtcNow)
            {
                return BadRequest(new { message = "過期時間必須是未來時間" });
            }

            // 生成唯一的 8 碼邀請碼
            var inviteCode = await PublicIdGenerator.GenerateUniqueAsync(
                async (code) => await _context.GroupInviteLinks.AnyAsync(l => l.Code == code),
                length: 8
            );

            var inviteLink = new GroupInviteLink
            {
                GroupId = groupId,
                Code = inviteCode,
                ExpiresAt = request.ExpiresAt,
                MaxUses = request.MaxUses,
                CreatedByUserId = userId,
                Note = request.Note
            };

            _context.GroupInviteLinks.Add(inviteLink);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Invite link created for group {GroupId} by user {UserId}, Code: {Code}", 
                groupId, userId, inviteCode);

            // 查詢創建者資訊
            var creator = await _context.Users.FindAsync(userId);

            var response = new InviteLinkResponse
            {
                Id = inviteLink.Id,
                GroupId = inviteLink.GroupId,
                Code = inviteLink.Code,
                ExpiresAt = inviteLink.ExpiresAt.ToTaipeiTime(),
                MaxUses = inviteLink.MaxUses,
                UsedCount = inviteLink.UsedCount,
                IsActive = inviteLink.IsActive,
                IsExpired = inviteLink.IsExpired(),
                IsMaxUsesReached = inviteLink.IsMaxUsesReached(),
                IsValid = inviteLink.IsValid(),
                Note = inviteLink.Note,
                CreatedByUserId = inviteLink.CreatedByUserId,
                CreatedByUserName = creator?.Name ?? creator?.LineName ?? "未知",
                CreatedAt = inviteLink.CreatedAt.ToTaipeiTime()
            };

            return CreatedAtAction(nameof(GetInviteLinks), new { groupId }, new
            {
                success = true,
                message = "邀請連結創建成功",
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating invite link for group {GroupId}", groupId);
            return StatusCode(500, new { message = "創建邀請連結時發生錯誤" });
        }
    }

    /// <summary>
    /// 取得球團所有邀請連結（管理員）
    /// </summary>
    [HttpGet("{groupId}/invite-links")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetInviteLinks(int groupId)
    {
        try
        {
            var userId = GetCurrentUserId();

            var group = await _context.Groups.FindAsync(groupId);
            if (group == null)
            {
                return NotFound(new { message = "找不到該球團" });
            }

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以查看邀請連結" });
            }

            var inviteLinks = await _context.GroupInviteLinks
                .Where(l => l.GroupId == groupId)
                .Include(l => l.CreatedByUser)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            var response = inviteLinks.Select(link => new InviteLinkResponse
            {
                Id = link.Id,
                GroupId = link.GroupId,
                Code = link.Code,
                ExpiresAt = link.ExpiresAt.ToTaipeiTime(),
                MaxUses = link.MaxUses,
                UsedCount = link.UsedCount,
                IsActive = link.IsActive,
                IsExpired = link.IsExpired(),
                IsMaxUsesReached = link.IsMaxUsesReached(),
                IsValid = link.IsValid(),
                Note = link.Note,
                CreatedByUserId = link.CreatedByUserId,
                CreatedByUserName = link.CreatedByUser?.Name ?? link.CreatedByUser?.LineName ?? "未知",
                CreatedAt = link.CreatedAt.ToTaipeiTime()
            }).ToList();

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting invite links for group {GroupId}", groupId);
            return StatusCode(500, new { message = "取得邀請連結時發生錯誤" });
        }
    }

    /// <summary>
    /// 透過邀請連結加入球團
    /// </summary>
    [HttpPost("join-by-link")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status410Gone)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> JoinByInviteLink([FromBody] JoinByInviteLinkRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            // 尋找邀請連結
            var inviteLink = await _context.GroupInviteLinks
                .Include(l => l.Group)
                .FirstOrDefaultAsync(l => l.Code == request.InviteCode);

            if (inviteLink == null)
            {
                return NotFound(new { message = "找不到該邀請連結，請確認邀請碼是否正確" });
            }

            // 檢查連結是否有效
            if (!inviteLink.IsActive)
            {
                return StatusCode(410, new { message = "此邀請連結已被停用" });
            }

            if (inviteLink.IsExpired())
            {
                return StatusCode(410, new { message = "此邀請連結已過期" });
            }

            if (inviteLink.IsMaxUsesReached())
            {
                return StatusCode(410, new { message = "此邀請連結已達使用次數上限" });
            }

            // 檢查是否已經是成員
            var existingMember = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == inviteLink.GroupId && gm.UserId == userId);

            if (existingMember != null)
            {
                return Conflict(new { message = "您已經是該球團的成員" });
            }

            // 加入成員
            var groupMember = new GroupMember
            {
                GroupId = inviteLink.GroupId,
                UserId = userId,
                Role = GroupRole.Member
            };

            _context.GroupMembers.Add(groupMember);

            // 更新邀請連結使用次數
            inviteLink.UsedCount++;
            inviteLink.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} joined group {GroupId} via invite link {Code}", 
                userId, inviteLink.GroupId, request.InviteCode);

            // 查詢用戶資料
            var user = await _context.Users.FindAsync(userId);

            var memberResponse = new GroupMemberResponse
            {
                UserId = userId,
                UserName = user?.Name ?? user?.LineName ?? "未設定",
                LineName = user?.LineName,
                Phone = user?.Phone,
                Email = user?.Email,
                Role = GroupRole.Member,
                JoinedAt = groupMember.JoinedAt
            };

            return CreatedAtAction(nameof(GetGroupMembers), new { groupId = inviteLink.GroupId }, new
            {
                success = true,
                message = "成功透過邀請連結加入球團",
                data = new
                {
                    group = new
                    {
                        id = inviteLink.Group?.Id,
                        name = inviteLink.Group?.Name,
                        sport = inviteLink.Group?.Sport
                    },
                    member = memberResponse
                }
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining group by invite link");
            return StatusCode(500, new { message = "透過邀請連結加入球團時發生錯誤" });
        }
    }

    /// <summary>
    /// 停用/啟用邀請連結（管理員）
    /// </summary>
    [HttpPatch("{groupId}/invite-links/{linkId}/toggle")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ToggleInviteLink(int groupId, int linkId)
    {
        try
        {
            var userId = GetCurrentUserId();

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以管理邀請連結" });
            }

            var inviteLink = await _context.GroupInviteLinks
                .FirstOrDefaultAsync(l => l.Id == linkId && l.GroupId == groupId);

            if (inviteLink == null)
            {
                return NotFound(new { message = "找不到該邀請連結" });
            }

            inviteLink.IsActive = !inviteLink.IsActive;
            inviteLink.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Invite link {LinkId} for group {GroupId} {Action} by user {UserId}", 
                linkId, groupId, inviteLink.IsActive ? "activated" : "deactivated", userId);

            return Ok(new
            {
                success = true,
                message = inviteLink.IsActive ? "邀請連結已啟用" : "邀請連結已停用",
                data = new { isActive = inviteLink.IsActive }
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling invite link {LinkId}", linkId);
            return StatusCode(500, new { message = "切換邀請連結狀態時發生錯誤" });
        }
    }

    /// <summary>
    /// 刪除邀請連結（管理員）
    /// </summary>
    [HttpDelete("{groupId}/invite-links/{linkId}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteInviteLink(int groupId, int linkId)
    {
        try
        {
            var userId = GetCurrentUserId();

            // 檢查是否為管理員
            if (!await IsGroupAdminAsync(groupId, userId))
            {
                return StatusCode(403, new { message = "只有管理員可以刪除邀請連結" });
            }

            var inviteLink = await _context.GroupInviteLinks
                .FirstOrDefaultAsync(l => l.Id == linkId && l.GroupId == groupId);

            if (inviteLink == null)
            {
                return NotFound(new { message = "找不到該邀請連結" });
            }

            _context.GroupInviteLinks.Remove(inviteLink);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Invite link {LinkId} for group {GroupId} deleted by user {UserId}", 
                linkId, groupId, userId);

            return Ok(new
            {
                success = true,
                message = "邀請連結已刪除"
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting invite link {LinkId}", linkId);
            return StatusCode(500, new { message = "刪除邀請連結時發生錯誤" });
        }
    }

    #endregion
}
