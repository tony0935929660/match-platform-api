using Microsoft.AspNetCore.Mvc;
using MatchPlatformApi.Models;
using MatchPlatformApi.Data;
using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.DTOs;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/score-records")]
public class ScoreRecordController : ControllerBase
{
    private readonly AppDbContext _context;
    public ScoreRecordController(AppDbContext context)
    {
        _context = context;
    }

    // 1. Create (POST)
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ScoreRecordCreateRequest request)
    {
        var record = new ScoreRecord
        {
            MatchId = request.MatchId,
            TeamHomeScore = request.TeamHomeScore,
            TeamHomePlayers = request.TeamHomePlayers,
            TeamGuestScore = request.TeamGuestScore,
            TeamGuestPlayers = request.TeamGuestPlayers,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ScoreRecords.Add(record);
        await _context.SaveChangesAsync();
        var response = new ScoreRecordResponse
        {
            Id = record.Id,
            MatchId = record.MatchId,
            TeamHomeScore = record.TeamHomeScore,
            TeamHomePlayers = record.TeamHomePlayers,
            TeamGuestScore = record.TeamGuestScore,
            TeamGuestPlayers = record.TeamGuestPlayers,
            CreatedAt = record.CreatedAt,
            UpdatedAt = record.UpdatedAt
        };
        return CreatedAtAction(nameof(GetById), new { id = record.Id }, response);
    }

    // 2. Delete (DELETE)
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _context.ScoreRecords.FindAsync(id);
        if (record == null)
            return NotFound();
        _context.ScoreRecords.Remove(record);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // 3. Get by Id (GET)
    [HttpGet("{id}")]
    public async Task<ActionResult<ScoreRecordResponse>> GetById(int id)
    {
        var record = await _context.ScoreRecords.FindAsync(id);
        if (record == null)
            return NotFound();
        // 取得球員名稱
        var homePlayers = await _context.Users
            .Where(u => record.TeamHomePlayers.Contains(u.Id))
            .Select(u => u.Name ?? u.LineName ?? u.LineId)
            .ToListAsync();
        var guestPlayers = await _context.Users
            .Where(u => record.TeamGuestPlayers.Contains(u.Id))
            .Select(u => u.Name ?? u.LineName ?? u.LineId)
            .ToListAsync();
        var response = new ScoreRecordResponse
        {
            Id = record.Id,
            MatchId = record.MatchId,
            TeamHomeScore = record.TeamHomeScore,
            TeamHomePlayers = record.TeamHomePlayers,
            TeamGuestScore = record.TeamGuestScore,
            TeamGuestPlayers = record.TeamGuestPlayers,
            CreatedAt = record.CreatedAt,
            UpdatedAt = record.UpdatedAt,
            TeamHomePlayerNames = homePlayers,
            TeamGuestPlayerNames = guestPlayers
        };
        return Ok(response);
    }
}
