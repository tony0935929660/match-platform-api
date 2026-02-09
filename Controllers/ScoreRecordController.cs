using Microsoft.AspNetCore.Mvc;
using MatchPlatformApi.Models;
using MatchPlatformApi.Data;
using Microsoft.EntityFrameworkCore;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScoreRecordController : ControllerBase
{
    private readonly AppDbContext _context;
    public ScoreRecordController(AppDbContext context)
    {
        _context = context;
    }

    // 1. Create (POST)
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ScoreRecord record)
    {
        // GameDate 已移除，不需處理
        _context.ScoreRecords.Add(record);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = record.Id }, record);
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

    // 3. List (GET)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ScoreRecord>>> List()
    {
        var records = await _context.ScoreRecords.ToListAsync(); // GameDate 已移除
        return Ok(records);
    }

    // (Optional) Get by Id for CreatedAtAction
    [HttpGet("{id}")]
    public async Task<ActionResult<ScoreRecord>> GetById(int id)
    {
        var record = await _context.ScoreRecords.FindAsync(id);
        if (record == null)
            return NotFound();
        return Ok(record);
    }
}
