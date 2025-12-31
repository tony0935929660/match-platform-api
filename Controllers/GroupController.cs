using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Models;
using MatchPlatformApi.Enums;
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

    /// <summary>
    /// 取得當前登入的使用者 ID
    /// </summary>
    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid token");
        }
        return userId;
    }

    /// <summary>
    /// 檢查使用者是否為球團管理員
    /// </summary>
    private async Task<bool> IsGroupAdminAsync(int groupId, int userId)
    {
        return await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == groupId && gm.UserId == userId && gm.Role == GroupRole.Admin);
    }

    /// <summary>
    /// 取得使用者在球團中的角色
    /// </summary>
    private async Task<GroupRole?> GetUserRoleInGroupAsync(int groupId, int userId)
    {
        var member = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);
        return member?.Role;
    }

    #endregion

    #region Group CRUD

    /// <summary>
    /// 建立球團（創建者自動成為管理員）
    /// </summary>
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

            // 建立球團
            var group = new Group
            {
                Name = request.Name,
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

            _logger.LogInformation("Group created: {GroupId} by user {UserId}", group.Id, userId);

            var response = new GroupResponse
            {
                Id = group.Id,
                Name = group.Name,
                Sport = group.Sport,
                Description = group.Description,
                Court = group.Court,
                Address = group.Address,
                Phone = group.Phone,
                Email = group.Email,
                WebsiteUrl = group.WebsiteUrl,
                MemberCount = 1,
                MyRole = GroupRole.Admin,
                CreatedAt = group.CreatedAt,
                UpdatedAt = group.UpdatedAt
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

    /// <summary>
    /// 取得所有球團列表
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllGroups()
    {
        try
        {
            var userId = GetCurrentUserId();

            var groups = await _context.Groups
                .Select(g => new
                {
                    Group = g,
                    MemberCount = _context.GroupMembers.Count(gm => gm.GroupId == g.Id),
                    MyRole = _context.GroupMembers
                        .Where(gm => gm.GroupId == g.Id && gm.UserId == userId)
                        .Select(gm => (GroupRole?)gm.Role)
                        .FirstOrDefault()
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
                CreatedAt = g.Group.CreatedAt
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

    /// <summary>
    /// 取得單一球團詳情
    /// </summary>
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
                Sport = group.Sport,
                Description = group.Description,
                Court = group.Court,
                Address = group.Address,
                Phone = group.Phone,
                Email = group.Email,
                WebsiteUrl = group.WebsiteUrl,
                MemberCount = memberCount,
                MyRole = myRole,
                CreatedAt = group.CreatedAt,
                UpdatedAt = group.UpdatedAt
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

    /// <summary>
    /// 更新球團資訊（限管理員）
    /// </summary>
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
                Sport = group.Sport,
                Description = group.Description,
                Court = group.Court,
                Address = group.Address,
                Phone = group.Phone,
                Email = group.Email,
                WebsiteUrl = group.WebsiteUrl,
                MemberCount = memberCount,
                MyRole = GroupRole.Admin,
                CreatedAt = group.CreatedAt,
                UpdatedAt = group.UpdatedAt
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

    /// <summary>
    /// 刪除球團（限管理員）
    /// </summary>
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

    /// <summary>
    /// 取得球團成員列表（所有人可看）
    /// </summary>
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
                    JoinedAt = gm.JoinedAt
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

    /// <summary>
    /// 邀請成員加入球團（限管理員）
    /// </summary>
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

            // 檢查被邀請的使用者是否存在
            var invitedUser = await _context.Users.FindAsync(request.UserId);
            if (invitedUser == null)
            {
                return NotFound(new { message = "找不到該使用者" });
            }

            // 檢查是否已經是成員
            var existingMember = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == request.UserId);
            if (existingMember != null)
            {
                return Conflict(new { message = "該使用者已經是球團成員" });
            }

            // 加入成員
            var groupMember = new GroupMember
            {
                GroupId = groupId,
                UserId = request.UserId,
                Role = request.Role
            };

            _context.GroupMembers.Add(groupMember);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {InvitedUserId} added to group {GroupId} by user {UserId}", 
                request.UserId, groupId, userId);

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

    /// <summary>
    /// 更改成員角色（限管理員）
    /// </summary>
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

    /// <summary>
    /// 踢出成員（限管理員）
    /// </summary>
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

    /// <summary>
    /// 退出球團（限非管理員）
    /// </summary>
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
}
