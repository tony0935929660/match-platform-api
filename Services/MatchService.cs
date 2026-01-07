using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.Models;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Services;

public interface IMatchService
{
    Task<MatchResponse?> CreateMatchAsync(CreateMatchRequest request, int userId);
    Task<MatchResponse?> GetMatchByIdAsync(int id, int? currentUserId = null);
    Task<IEnumerable<MatchListResponse>> GetMatchesAsync(Area? area = null, DateTime? date = null, string? participationStatus = null, string? keyword = null, Sport? sport = null, int currentUserId = 0, int pageNumber = 1, int pageSize = 10);
    Task<MatchResponse?> UpdateMatchAsync(int id, UpdateMatchRequest request, int userId);
    Task<bool> DeleteMatchAsync(int id, int userId);
    Task<bool> IsMatchOwnerAsync(int matchId, int userId);
    Task<JoinMatchResponse> JoinMatchAsync(int matchId, int userId);
    Task<bool> LeaveMatchAsync(int matchId, int userId);
    Task<IEnumerable<ParticipantResponse>> GetMatchParticipantsAsync(int matchId);
}

public class MatchService : IMatchService
{
    private readonly AppDbContext _context;
    private readonly ILogger<MatchService> _logger;

    public MatchService(AppDbContext context, ILogger<MatchService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MatchResponse?> CreateMatchAsync(CreateMatchRequest request, int userId)
    {
        try
        {
            // // 檢查使用者是否為已通過的商家
            // var merchant = await _context.Merchants
            //     .FirstOrDefaultAsync(m => m.UserId == userId && m.Status == MerchantStatus.Approved);
            
            // if (merchant == null)
            // {
            //     _logger.LogWarning("User {UserId} attempted to create match but is not an approved merchant", userId);
            //     return null;
            // }

            // 如果指定了 GroupId，檢查使用者是否為該球團成員
            if (request.GroupId.HasValue)
            {
                var isMember = await _context.GroupMembers
                    .AnyAsync(gm => gm.GroupId == request.GroupId.Value && gm.UserId == userId);
                
                if (!isMember)
                {
                    _logger.LogWarning("User {UserId} attempted to create match for group {GroupId} but is not a member", 
                        userId, request.GroupId);
                    return null;
                }
            }

            var match = new Match
            {
                Name = request.Name,
                Court = request.Court,
                Area = request.Area,
                Sport = request.Sport,
                Address = request.Address,
                DateTime = request.DateTime,
                EndDateTime = request.EndDateTime,
                Price = request.Price,
                Unit = request.Unit,
                GroupId = request.GroupId,
                RequiredPeople = request.RequiredPeople,
                MaxGrade = request.MaxGrade,
                MinGrade = request.MinGrade,
                Remark = request.Remark,
                IsGuestPlayerAllowed = request.IsGuestPlayerAllowed,
                GuestPlayerJoinBeforeStartMinutes = request.GuestPlayerJoinBeforeStartMinutes,
                IsScoreRecordEnabled = request.IsScoreRecordEnabled,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Matches.Add(match);
            await _context.SaveChangesAsync();

            var hostParticipant = new Participant
            {
                MatchId = match.Id,
                UserId = userId,
                Role = Role.Host,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Participants.Add(hostParticipant);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Match created with ID: {MatchId} by approved merchant User: {UserId}", match.Id, userId);

            // 取得 Group 名稱（如果有的話）
            string? groupName = null;
            if (request.GroupId.HasValue)
            {
                groupName = await _context.Groups
                    .Where(g => g.Id == request.GroupId.Value)
                    .Select(g => g.Name)
                    .FirstOrDefaultAsync();
            }

            return new MatchResponse(
                match.Id,
                match.Name,
                match.Court,
                match.Area,
                match.Sport,
                match.Address,
                match.DateTime,
                match.EndDateTime,
                match.Price,
                match.Unit,
                match.GroupId,
                groupName,
                match.RequiredPeople,
                match.MaxGrade,
                match.MinGrade,
                match.Remark,
                match.IsGuestPlayerAllowed,
                match.GuestPlayerJoinBeforeStartMinutes,
                match.IsScoreRecordEnabled,
                match.CreatedAt,
                match.UpdatedAt,
                Role.Host  // 創建者自動成為Host
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating match for user: {UserId}", userId);
            return null;
        }
    }

    public async Task<MatchResponse?> GetMatchByIdAsync(int id, int? currentUserId = null)
    {
        try
        {
            var match = await _context.Matches
                .Include(m => m.Group)
                .FirstOrDefaultAsync(m => m.Id == id);
            
            if (match == null)
                return null;

            // 檢查使用者是否有權限查看此 match
            if (currentUserId.HasValue)
            {
                if (!await CanUserViewMatchAsync(match, currentUserId.Value))
                {
                    return null;
                }
            }

            Role? userRole = null;
            
            // 如果有提供當前用戶ID，查詢該用戶在此牌局的角色
            if (currentUserId.HasValue)
            {
                var participant = await _context.Participants
                    .FirstOrDefaultAsync(p => p.MatchId == id && p.UserId == currentUserId.Value);
                
                userRole = participant?.Role;
            }

            return new MatchResponse(
                match.Id,
                match.Name,
                match.Court,
                match.Area,
                match.Sport,
                match.Address,
                match.DateTime,
                match.EndDateTime,
                match.Price,
                match.Unit,
                match.GroupId,
                match.Group?.Name,
                match.RequiredPeople,
                match.MaxGrade,
                match.MinGrade,
                match.Remark,
                match.IsGuestPlayerAllowed,
                match.GuestPlayerJoinBeforeStartMinutes,
                match.IsScoreRecordEnabled,
                match.CreatedAt,
                match.UpdatedAt,
                userRole
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting match by ID: {MatchId}", id);
            return null;
        }
    }

    public async Task<IEnumerable<MatchListResponse>> GetMatchesAsync(Area? area = null, DateTime? date = null, string? participationStatus = null, string? keyword = null, Sport? sport = null, int currentUserId = 0, int pageNumber = 1, int pageSize = 10)
    {
        try
        {
            _logger.LogInformation($"MatchService.GetMatchesAsync called with: area={area}, date={date}, participationStatus={participationStatus}, keyword={keyword}, sport={sport}, currentUserId={currentUserId}");

            var query = _context.Matches
                .Include(m => m.Participants)
                .ThenInclude(p => p.User)
                .Include(m => m.Group)
                .AsQueryable();

            // 取得初始資料數量
            var initialCount = await query.CountAsync();
            _logger.LogInformation($"Initial match count: {initialCount}");

            if (area.HasValue)
            {
                query = query.Where(m => m.Area == area.Value);
                var areaCount = await query.CountAsync();
                _logger.LogInformation($"After area filter ({area}): {areaCount}");
            }

            if (date.HasValue)
            {
                var targetDate = date.Value.Date;
                query = query.Where(m => m.DateTime.Date == targetDate);
                var dateCount = await query.CountAsync();
                _logger.LogInformation($"After date filter ({targetDate}): {dateCount}");
            }

            // 新增：關鍵字篩選（搜尋 Name 欄位）
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(m => m.Name.Contains(keyword));
                var keywordCount = await query.CountAsync();
                _logger.LogInformation($"After keyword filter ({keyword}): {keywordCount}");
            }

            // 新增：運動類型篩選
            if (sport.HasValue)
            {
                query = query.Where(m => m.Sport == sport.Value);
                var sportCount = await query.CountAsync();
                _logger.LogInformation($"After sport filter ({sport}): {sportCount}");
            }

            // 參與狀態篩選（現在 currentUserId 一定有值）
            if (!string.IsNullOrEmpty(participationStatus))
            {
                _logger.LogInformation($"Applying participation filter: {participationStatus} for user {currentUserId}");
                
                if (participationStatus == "joined")
                {
                    // 只顯示已參與的揪團
                    query = query.Where(m => m.Participants.Any(p => p.UserId == currentUserId));
                }
                else if (participationStatus == "not-joined")
                {
                    // 只顯示未參與的揪團
                    query = query.Where(m => !m.Participants.Any(p => p.UserId == currentUserId));
                }
                
                var participationCount = await query.CountAsync();
                _logger.LogInformation($"After participation filter ({participationStatus}): {participationCount}");
            }
            else
            {
                _logger.LogInformation($"No participation filter applied");
            }

            query = query.Where(m => m.DateTime > DateTime.UtcNow);
            var futureCount = await query.CountAsync();
            _logger.LogInformation($"After future date filter: {futureCount}");

            var matches = await query
                .OrderBy(m => m.DateTime)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // 過濾出使用者可以看到的 match
            var visibleMatches = new List<Match>();
            foreach (var match in matches)
            {
                if (await CanUserViewMatchAsync(match, currentUserId))
                {
                    visibleMatches.Add(match);
                }
            }

            return visibleMatches.Select(m => 
            {
                var host = m.Participants.FirstOrDefault(p => p.Role == Role.Host);
                var participants = m.Participants.Where(p => p.Role == Role.Participant).ToList();
                
                // 查詢當前用戶在此牌局的角色
                Role? userRole = null;
                if (currentUserId > 0)
                {
                    var currentUserParticipant = m.Participants.FirstOrDefault(p => p.UserId == currentUserId);
                    userRole = currentUserParticipant?.Role;
                }

                return new MatchListResponse(
                    m.Id,
                    m.Name,           // 0. 牌局名稱
                    m.Court,           // 1. 場地
                    m.Area,            // 2. 地區
                    m.Sport,           // 3. 運動類型
                    m.Address,         // 4. 地址
                    host?.User?.Name ?? host?.User?.LineName ?? "Unknown", // 5. 揪團人名字
                    participants.Select(p => p.User?.Name ?? p.User?.LineName ?? "Unknown").ToList(), // 6. 參與者名字列表
                    m.MaxGrade,       // 7. 最高等級
                    m.MinGrade,       // 8. 最低等級
                    m.Price,          // 9. 費用
                    m.Unit,           // 10. 時間單位
                    m.DateTime,       // 11. 開始時間
                    m.EndDateTime,    // 12. 結束時間
                    m.Remark,         // 13. 備註
                    m.RequiredPeople, // 14. 需要人數
                    m.GroupId,        // 15. 球團 ID
                    m.Group?.Name,    // 16. 球團名稱
                    m.IsGuestPlayerAllowed, // 17. 是否允許臨打
                    m.GuestPlayerJoinBeforeStartMinutes, // 18. 臨打可提前加入分鐘數
                    m.IsScoreRecordEnabled, // 19. 是否啟用比分記錄
                    userRole          // 20. 當前用戶在此牌局的角色
                );
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting matches list");
            return Enumerable.Empty<MatchListResponse>();
        }
    }

    public async Task<MatchResponse?> UpdateMatchAsync(int id, UpdateMatchRequest request, int userId)
    {
        try
        {
            var match = await _context.Matches.FindAsync(id);
            
            if (match == null)
                return null;

            if (!await IsMatchOwnerAsync(id, userId))
                return null;

            if (!string.IsNullOrEmpty(request.Name))
                match.Name = request.Name;

            if (!string.IsNullOrEmpty(request.Court))
                match.Court = request.Court;
            
            if (request.Area.HasValue)
                match.Area = request.Area.Value;
            
            if (request.Sport.HasValue)
                match.Sport = request.Sport.Value;
            
            if (!string.IsNullOrEmpty(request.Address))
                match.Address = request.Address;
            
            if (request.DateTime.HasValue)
                match.DateTime = request.DateTime.Value;
            
            if (request.EndDateTime.HasValue)
                match.EndDateTime = request.EndDateTime.Value;
            
            if (request.Price.HasValue)
                match.Price = request.Price.Value;
            
            if (request.Unit.HasValue)
                match.Unit = request.Unit.Value;
            
            if (request.RequiredPeople.HasValue)
                match.RequiredPeople = request.RequiredPeople.Value;
            
            if (request.MaxGrade.HasValue)
                match.MaxGrade = request.MaxGrade.Value;
            
            if (request.MinGrade.HasValue)
                match.MinGrade = request.MinGrade.Value;
            
            if (request.Remark != null)
                match.Remark = request.Remark;
            
            if (request.IsGuestPlayerAllowed.HasValue)
                match.IsGuestPlayerAllowed = request.IsGuestPlayerAllowed.Value;
            
            if (request.GuestPlayerJoinBeforeStartMinutes.HasValue)
                match.GuestPlayerJoinBeforeStartMinutes = request.GuestPlayerJoinBeforeStartMinutes.Value;
            
            if (request.IsScoreRecordEnabled.HasValue)
                match.IsScoreRecordEnabled = request.IsScoreRecordEnabled.Value;

            match.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Match updated: {MatchId} by User: {UserId}", id, userId);

            // 重新載入 Group 資訊
            await _context.Entry(match).Reference(m => m.Group).LoadAsync();

            return new MatchResponse(
                match.Id,
                match.Name,
                match.Court,
                match.Area,
                match.Sport,
                match.Address,
                match.DateTime,
                match.EndDateTime,
                match.Price,
                match.Unit,
                match.GroupId,
                match.Group?.Name,
                match.RequiredPeople,
                match.MaxGrade,
                match.MinGrade,
                match.Remark,
                match.IsGuestPlayerAllowed,
                match.GuestPlayerJoinBeforeStartMinutes,
                match.IsScoreRecordEnabled,
                match.CreatedAt,
                match.UpdatedAt,
                Role.Host  // 能更新的用戶必定是Host
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating match: {MatchId} for user: {UserId}", id, userId);
            return null;
        }
    }

    public async Task<bool> DeleteMatchAsync(int id, int userId)
    {
        try
        {
            var match = await _context.Matches.FindAsync(id);
            
            if (match == null)
                return false;

            if (!await IsMatchOwnerAsync(id, userId))
                return false;

            var participants = await _context.Participants
                .Where(p => p.MatchId == id)
                .ToListAsync();
            
            _context.Participants.RemoveRange(participants);
            _context.Matches.Remove(match);
            
            await _context.SaveChangesAsync();

            _logger.LogInformation("Match deleted: {MatchId} by User: {UserId}", id, userId);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting match: {MatchId} for user: {UserId}", id, userId);
            return false;
        }
    }

    public async Task<bool> IsMatchOwnerAsync(int matchId, int userId)
    {
        return await _context.Participants
            .AnyAsync(p => p.MatchId == matchId && p.UserId == userId && p.Role == Role.Host);
    }

    private async Task<bool> CanUserViewMatchAsync(Match match, int userId)
    {
        // 如果沒有 GroupId，所有人都能看到
        if (!match.GroupId.HasValue)
        {
            return true;
        }

        // 檢查使用者是否為該球團成員
        var isGroupMember = await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == match.GroupId.Value && gm.UserId == userId);

        // 如果是球團成員，可以看到
        if (isGroupMember)
        {
            return true;
        }

        // 如果不是球團成員，檢查是否允許臨打且已到開放時間
        if (match.IsGuestPlayerAllowed == true && match.GuestPlayerJoinBeforeStartMinutes.HasValue)
        {
            var guestPlayerOpenTime = match.DateTime.AddMinutes(-match.GuestPlayerJoinBeforeStartMinutes.Value);
            if (DateTime.UtcNow >= guestPlayerOpenTime)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<JoinMatchResponse> JoinMatchAsync(int matchId, int userId)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Phone == null)
            {
                return new JoinMatchResponse(false, "用戶不存在或未填寫電話號碼，無法加入媒合活動", Role.Participant, 0, 0);
            }

            var match = await _context.Matches.FindAsync(matchId);
            if (match == null)
            {
                return new JoinMatchResponse(false, "媒合活動不存在", Role.Participant, 0, 0);
            }

            if (match.DateTime <= DateTime.UtcNow)
            {
                return new JoinMatchResponse(false, "媒合活動已過期，無法加入", Role.Participant, 0, match.RequiredPeople);
            }

            // 檢查使用者是否有權限查看/加入此 match
            if (!await CanUserViewMatchAsync(match, userId))
            {
                return new JoinMatchResponse(false, "您沒有權限加入此媒合活動", Role.Participant, 0, match.RequiredPeople);
            }

            var existingParticipant = await _context.Participants
                .FirstOrDefaultAsync(p => p.MatchId == matchId && p.UserId == userId);

            if (existingParticipant != null)
            {
                return new JoinMatchResponse(false, "您已經加入此媒合活動", existingParticipant.Role, 0, match.RequiredPeople);
            }

            var currentParticipants = await _context.Participants
                .Where(p => p.MatchId == matchId && p.Role == Role.Participant)
                .CountAsync();

            var totalParticipants = await _context.Participants
                .Where(p => p.MatchId == matchId)
                .CountAsync();

            Role assignedRole = Role.Participant;
            string message = "成功加入媒合活動";

            if (match.RequiredPeople.HasValue && currentParticipants >= match.RequiredPeople.Value)
            {
                assignedRole = Role.Alternative;
                message = "活動已滿額，您已加入候補名單";
            }

            var participant = new Participant
            {
                MatchId = matchId,
                UserId = userId,
                Role = assignedRole,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Participants.Add(participant);
            await _context.SaveChangesAsync();

            var finalParticipantCount = assignedRole == Role.Participant ? currentParticipants + 1 : currentParticipants;

            _logger.LogInformation("User {UserId} joined match {MatchId} as {Role}", userId, matchId, assignedRole);

            return new JoinMatchResponse(true, message, assignedRole, finalParticipantCount, match.RequiredPeople);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining match: {MatchId} for user: {UserId}", matchId, userId);
            return new JoinMatchResponse(false, "加入媒合活動時發生錯誤", Role.Participant, 0, 0);
        }
    }

    public async Task<bool> LeaveMatchAsync(int matchId, int userId)
    {
        try
        {
            var participant = await _context.Participants
                .FirstOrDefaultAsync(p => p.MatchId == matchId && p.UserId == userId);

            if (participant == null)
            {
                return false;
            }

            if (participant.Role == Role.Host)
            {
                return false;
            }
            

            var match = await _context.Matches.FindAsync(matchId);
            if (match != null && match.DateTime <= DateTime.UtcNow)
            {
                return false;
            }

            _context.Participants.Remove(participant);

            if (participant.Role == Role.Participant)
            {
                var nextAlternative = await _context.Participants
                    .Where(p => p.MatchId == matchId && p.Role == Role.Alternative)
                    .OrderBy(p => p.CreatedAt)
                    .FirstOrDefaultAsync();

                if (nextAlternative != null)
                {
                    nextAlternative.Role = Role.Participant;
                    nextAlternative.UpdatedAt = DateTime.UtcNow;
                    _logger.LogInformation("User {UserId} promoted from Alternative to Participant in match {MatchId}", 
                        nextAlternative.UserId, matchId);
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} left match {MatchId}", userId, matchId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leaving match: {MatchId} for user: {UserId}", matchId, userId);
            return false;
        }
    }

    public async Task<IEnumerable<ParticipantResponse>> GetMatchParticipantsAsync(int matchId)
    {
        try
        {
            var participants = await _context.Participants
                .Include(p => p.User)
                .Where(p => p.MatchId == matchId)
                .OrderBy(p => p.Role)
                .ThenBy(p => p.CreatedAt)
                .ToListAsync();

            return participants.Select(p => new ParticipantResponse(
                p.Id,
                p.UserId,
                p.User.Name ?? p.User.LineName ?? "",  // 優先使用自定義名稱，否則使用 LINE 名稱
                p.User.Phone,
                p.Role,
                p.CreatedAt
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting participants for match: {MatchId}", matchId);
            return Enumerable.Empty<ParticipantResponse>();
        }
    }
}
