using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Data;
using MatchPlatformApi.Models;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Enums;

namespace MatchPlatformApi.Services;

public interface IMatchService
{
    Task<MatchResponse?> CreateMatchAsync(CreateMatchRequest request, int userId);
    Task<MatchResponse?> GetMatchByIdAsync(int id);
    Task<IEnumerable<MatchListResponse>> GetMatchesAsync(Area? area = null, DateTime? date = null, int pageNumber = 1, int pageSize = 10);
    Task<MatchResponse?> UpdateMatchAsync(int id, UpdateMatchRequest request, int userId);
    Task<bool> DeleteMatchAsync(int id, int userId);
    Task<bool> IsMatchOwnerAsync(int matchId, int userId);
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
            var match = new Match
            {
                Court = request.Court,
                Area = request.Area,
                Address = request.Address,
                DateTime = request.DateTime,
                Price = request.Price,
                RequiredPeople = request.RequiredPeople,
                MaxGrade = request.MaxGrade,
                MinGrade = request.MinGrade,
                Remark = request.Remark,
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

            _logger.LogInformation("Match created with ID: {MatchId} by User: {UserId}", match.Id, userId);

            return new MatchResponse(
                match.Id,
                match.Court,
                match.Area,
                match.Address,
                match.DateTime,
                match.Price,
                match.RequiredPeople,
                match.MaxGrade,
                match.MinGrade,
                match.Remark,
                match.CreatedAt,
                match.UpdatedAt
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating match for user: {UserId}", userId);
            return null;
        }
    }

    public async Task<MatchResponse?> GetMatchByIdAsync(int id)
    {
        try
        {
            var match = await _context.Matches.FindAsync(id);
            
            if (match == null)
                return null;

            return new MatchResponse(
                match.Id,
                match.Court,
                match.Area,
                match.Address,
                match.DateTime,
                match.Price,
                match.RequiredPeople,
                match.MaxGrade,
                match.MinGrade,
                match.Remark,
                match.CreatedAt,
                match.UpdatedAt
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting match by ID: {MatchId}", id);
            return null;
        }
    }

    public async Task<IEnumerable<MatchListResponse>> GetMatchesAsync(Area? area = null, DateTime? date = null, int pageNumber = 1, int pageSize = 10)
    {
        try
        {
            var query = _context.Matches.AsQueryable();

            if (area.HasValue)
            {
                query = query.Where(m => m.Area == area.Value);
            }

            if (date.HasValue)
            {
                var targetDate = date.Value.Date;
                query = query.Where(m => m.DateTime.Date == targetDate);
            }

            query = query.Where(m => m.DateTime > DateTime.UtcNow);

            var matches = await query
                .OrderBy(m => m.DateTime)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return matches.Select(m => new MatchListResponse(
                m.Id,
                m.Court,
                m.Area,
                m.Address,
                m.DateTime,
                m.Price,
                m.RequiredPeople,
                m.MaxGrade,
                m.MinGrade,
                m.CreatedAt
            ));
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

            if (!string.IsNullOrEmpty(request.Court))
                match.Court = request.Court;
            
            if (request.Area.HasValue)
                match.Area = request.Area.Value;
            
            if (!string.IsNullOrEmpty(request.Address))
                match.Address = request.Address;
            
            if (request.DateTime.HasValue)
                match.DateTime = request.DateTime.Value;
            
            if (request.Price.HasValue)
                match.Price = request.Price.Value;
            
            if (request.RequiredPeople.HasValue)
                match.RequiredPeople = request.RequiredPeople.Value;
            
            if (request.MaxGrade.HasValue)
                match.MaxGrade = request.MaxGrade.Value;
            
            if (request.MinGrade.HasValue)
                match.MinGrade = request.MinGrade.Value;
            
            if (request.Remark != null)
                match.Remark = request.Remark;

            match.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Match updated: {MatchId} by User: {UserId}", id, userId);

            return new MatchResponse(
                match.Id,
                match.Court,
                match.Area,
                match.Address,
                match.DateTime,
                match.Price,
                match.RequiredPeople,
                match.MaxGrade,
                match.MinGrade,
                match.Remark,
                match.CreatedAt,
                match.UpdatedAt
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
}
