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
            TeamAName = request.TeamAName,
            TeamBName = request.TeamBName,
            TeamAScore = request.TeamAScore,
            TeamBScore = request.TeamBScore,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ScoreRecords.Add(record);
        await _context.SaveChangesAsync();
        var response = new ScoreRecordResponse
        {
            Id = record.Id,
            MatchId = record.MatchId,
            TeamAName = record.TeamAName,
            TeamBName = record.TeamBName,
            TeamAScore = record.TeamAScore,
            TeamBScore = record.TeamBScore,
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
        var response = new ScoreRecordResponse
        {
            Id = record.Id,
            MatchId = record.MatchId,
            TeamAName = record.TeamAName,
            TeamBName = record.TeamBName,
            TeamAScore = record.TeamAScore,
            TeamBScore = record.TeamBScore,
            CreatedAt = record.CreatedAt,
            UpdatedAt = record.UpdatedAt
        };
        return Ok(response);
    }
}
