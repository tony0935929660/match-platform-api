using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.Models;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Enums;
using MatchPlatformApi.Helpers;
using MatchPlatformApi.Extensions;

namespace MatchPlatformApi.Services;

public interface IMatchService
{
    Task<MatchResponse?> CreateMatchAsync(CreateMatchRequest request, int userId);
    Task<MatchResponse?> GetMatchByIdAsync(int id, int? currentUserId = null);
    Task<IEnumerable<MatchListResponse>?> GetMatchesAsync(Area? area = null, DateTime? date = null, string? participationStatus = null, string? keyword = null, Sport? sport = null, int? groupId = null, int currentUserId = 0, int pageNumber = 1, int pageSize = 10);
    Task<MatchResponse?> UpdateMatchAsync(int id, UpdateMatchRequest request, int userId);
    Task<bool> DeleteMatchAsync(int id, int userId);
    Task<bool> IsMatchOwnerAsync(int matchId, int userId);
    Task<JoinMatchResponse> JoinMatchAsync(int matchId, int userId);
    Task<bool> LeaveMatchAsync(int matchId, int userId);
    Task<IEnumerable<ParticipantResponse>> GetMatchParticipantsAsync(int matchId);
    Task<int> CreateUnpaidRecordsAsync(int matchId);
    Task<bool> IsGroupAdminAsync(int groupId, int userId);
    Task<List<ScoreRecordResponse>> GetScoreRecordsByMatchIdAsync(int matchId);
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
                DateTime = TimeZoneHelper.ConvertToUtc(request.DateTime),      // 前端傳來台北時間，轉為 UTC 儲存
                EndDateTime = TimeZoneHelper.ConvertToUtc(request.EndDateTime), // 前端傳來台北時間，轉為 UTC 儲存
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
                match.DateTime.ToTaipeiTime(),
                match.EndDateTime.ToTaipeiTime(),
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
                match.CreatedAt.ToTaipeiTime(),
                match.UpdatedAt.ToTaipeiTime(),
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
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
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
                var participant = match.Participants
                    .FirstOrDefault(p => p.UserId == currentUserId.Value);
                userRole = participant?.Role;
            }

            // 參加者姓名列表
            var participantNames = match.Participants
                .Where(p => p.Role == Role.Participant)
                .Select(p => p.User?.Name ?? p.User?.LineName ?? "Unknown")
                .ToList();

            // 新增：計算參與者人數（role=Participant）
            var participantCount = participantNames.Count;

            return new MatchResponse(
                match.Id,
                match.Name,
                match.Court,
                match.Area,
                match.Sport,
                match.Address,
                match.DateTime.ToTaipeiTime(),
                match.EndDateTime.ToTaipeiTime(),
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
                match.CreatedAt.ToTaipeiTime(),
                match.UpdatedAt.ToTaipeiTime(),
                userRole,
                participantNames,
                participantCount
            )
            ;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting match by ID: {MatchId}", id);
            return null;
        }
    }

    public async Task<IEnumerable<MatchListResponse>?> GetMatchesAsync(Area? area = null, DateTime? date = null, string? participationStatus = null, string? keyword = null, Sport? sport = null, int? groupId = null, int currentUserId = 0, int pageNumber = 1, int pageSize = 10)
    {
        try
        {
            _logger.LogInformation(
                "GetMatchesAsync called with: area={Area}, date={Date}, participationStatus={ParticipationStatus}, keyword={Keyword}, sport={Sport}, groupId={GroupId}, userId={UserId}, page={PageNumber}, pageSize={PageSize}",
                area, date, participationStatus, keyword, sport, groupId, currentUserId, pageNumber, pageSize);

            // 如果指定了 groupId，檢查使用者是否為該球團成員
            if (groupId.HasValue)
            {
                // 使用者必須登入才能使用 groupId 參數
                if (currentUserId == 0)
                {
                    _logger.LogWarning("Anonymous user attempted to filter by groupId={GroupId}", groupId);
                    return null;
                }

                var isMember = await _context.GroupMembers
                    .AnyAsync(gm => gm.GroupId == groupId.Value && gm.UserId == currentUserId);
                
                if (!isMember)
                {
                    _logger.LogWarning("User {UserId} attempted to filter by groupId={GroupId} but is not a member", 
                        currentUserId, groupId);
                    return null;
                }
            }

            // 優化 1: 一次性 Eager Loading 所有需要的資料，加上 AsNoTracking 提升效能
            var query = _context.Matches
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .Include(m => m.Group)
                .AsNoTracking()
                .AsQueryable();

            // 地區篩選
            if (area.HasValue)
            {
                query = query.Where(m => m.Area == area.Value);
            }

            // 日期篩選
            if (date.HasValue)
            {
                var targetDate = date.Value.Date;
                query = query.Where(m => m.DateTime.Date == targetDate);
            }

            // 關鍵字篩選（搜尋 Name 欄位）
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(m => m.Name.Contains(keyword));
            }

            // 運動類型篩選
            if (sport.HasValue)
            {
                query = query.Where(m => m.Sport == sport.Value);
            }

            // 球團篩選
            if (groupId.HasValue)
            {
                query = query.Where(m => m.GroupId == groupId.Value);
            }

            // 參與狀態篩選
            if (!string.IsNullOrEmpty(participationStatus))
            {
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
            }        // 顯示未來的揪團 + 正在執行中的揪團（尚未結束的）

            // 優化 2: 將權限檢查整合到 LINQ 查詢中，避免 N+1 問題
            // 先取得使用者的球團成員資格（只查詢一次）
            var userGroupIds = await _context.GroupMembers
                .Where(gm => gm.UserId == currentUserId)
                .Select(gm => gm.GroupId)
                .ToListAsync();

            // 整合權限檢查到主查詢
            // 權限邏輯：
            // 1. 沒有 GroupId 的揪團 -> 所有人可見
            // 2. 有 GroupId 的揪團 -> 只有球團成員可見
            // 3. 允許臨打且已到開放時間 -> 非成員也可見
            query = query.Where(m => 
                // 條件1: 沒有 GroupId（公開揪團）
                !m.GroupId.HasValue 
                ||
                // 條件2: 使用者是球團成員
                userGroupIds.Contains(m.GroupId.Value)
                ||
                // 條件3: 允許臨打且已到開放時間
                (m.IsGuestPlayerAllowed == true 
                 && m.GuestPlayerJoinBeforeStartMinutes.HasValue
                 && DateTime.UtcNow >= m.DateTime.AddMinutes(-m.GuestPlayerJoinBeforeStartMinutes.Value))
            );

            // 排序、分頁並執行查詢（只執行一次資料庫查詢）
            var now = DateTime.UtcNow;
            var matches = await query
                .ToListAsync();

            // 排序：未結束的排上面，依開始時間越近越上面；已結束的排下方，依結束時間越近現在越上面
            matches = matches
                .OrderBy(m => m.EndDateTime > now ? 0 : 1)
                .ThenBy(m => m.EndDateTime > now ? m.DateTime : m.EndDateTime)
                .ThenByDescending(m => m.EndDateTime > now ? DateTime.MinValue : m.EndDateTime)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            _logger.LogInformation("Found {Count} matches after filtering and pagination", matches.Count);

            // 優化 3: 在記憶體中處理資料映射（不需要額外查詢）
            return matches.Select(m => 
            {
                var host = m.Participants.FirstOrDefault(p => p.Role == Role.Host);
                var participants = m.Participants.Where(p => p.Role == Role.Participant).ToList();
                
                // 查詢當前用戶角色（已在記憶體中，不需要額外查詢）
                Role? userRole = m.Participants
                    .FirstOrDefault(p => p.UserId == currentUserId)
                    ?.Role;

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
                match.DateTime = TimeZoneHelper.ConvertToUtc(request.DateTime.Value);  // 前端傳來台北時間，轉為 UTC
            
            if (request.EndDateTime.HasValue)
                match.EndDateTime = TimeZoneHelper.ConvertToUtc(request.EndDateTime.Value);  // 前端傳來台北時間，轉為 UTC
            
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
                match.DateTime.ToTaipeiTime(),
                match.EndDateTime.ToTaipeiTime(),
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
                match.CreatedAt.ToTaipeiTime(),
                match.UpdatedAt.ToTaipeiTime(),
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
                p.CreatedAt.ToTaipeiTime()
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting participants for match: {MatchId}", matchId);
            return Enumerable.Empty<ParticipantResponse>();
        }
    }

    public async Task<int> CreateUnpaidRecordsAsync(int matchId)
    {
        var match = await _context.Matches
            .Include(m => m.Participants)
            .FirstOrDefaultAsync(m => m.Id == matchId);
        if (match == null || !match.GroupId.HasValue)
            return 0;

        var start = match.DateTime;
        var end = match.EndDateTime;
        var groupId = match.GroupId;

        var participants = match.Participants
            .Where(p => p.Role == Role.Participant)
            .ToList();
        var groupMemberUserIds = _context.GroupMembers.Where(gm => gm.GroupId == groupId.Value).Select(gm => gm.UserId).ToHashSet();
        var unpaidRecords = new List<GroupPaymentRecord>();

        foreach (var p in participants)
        {
            bool isGuest = !groupMemberUserIds.Contains(p.UserId);
            bool exists;

            // 非 group member，只要沒紀錄就新增
            exists = await _context.GroupPaymentRecords.AnyAsync(r =>
                r.GroupId == groupId.Value && r.UserId == p.UserId && r.MatchId == match.Id);

            if (!isGuest && !exists)
            {
                // group member，需判斷是否有重疊紀錄
                exists = await _context.GroupPaymentRecords.AnyAsync(r =>
                    r.GroupId == groupId.Value &&
                    r.UserId == p.UserId &&
                    r.StartDate <= start && r.EndDate >= end);
            }

            if (!exists)
            {
                unpaidRecords.Add(new GroupPaymentRecord
                {
                    MatchId = match.Id,
                    GroupId = groupId.Value,
                    UserId = p.UserId,
                    PaymentType = PaymentType.Single,
                    Amount = MatchHelper.CalculateMatchFee(match, match.Participants.Count),
                    IsPaid = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }
        }

        if (unpaidRecords.Count > 0)
        {
            await _context.GroupPaymentRecords.AddRangeAsync(unpaidRecords);
            await _context.SaveChangesAsync();
        }

        return unpaidRecords.Count;
    }

    public async Task<bool> IsGroupAdminAsync(int groupId, int userId)
    {
        return await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == groupId && gm.UserId == userId && gm.Role == GroupRole.Admin);
    }

    public async Task<List<ScoreRecordResponse>> GetScoreRecordsByMatchIdAsync(int matchId)
    {
        var records = await _context.ScoreRecords
            .Where(r => r.MatchId == matchId)
            .OrderBy(r => r.Id)
            .ToListAsync();

        // 取得所有相關球員ID
        var allPlayerIds = records.SelectMany(r => r.TeamHomePlayers.Concat(r.TeamGuestPlayers)).Distinct().ToList();
        var userDict = await _context.Users
            .Where(u => allPlayerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name ?? u.LineName ?? u.LineId);

        return records.Select(r => new ScoreRecordResponse
        {
            Id = r.Id,
            MatchId = r.MatchId,
            TeamHomeScore = r.TeamHomeScore,
            TeamHomePlayers = r.TeamHomePlayers,
            TeamGuestScore = r.TeamGuestScore,
            TeamGuestPlayers = r.TeamGuestPlayers,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt,
            TeamHomePlayerNames = r.TeamHomePlayers.Select(pid => userDict.ContainsKey(pid) ? userDict[pid] : "").ToList(),
            TeamGuestPlayerNames = r.TeamGuestPlayers.Select(pid => userDict.ContainsKey(pid) ? userDict[pid] : "").ToList()
        }).ToList();
    }
}
