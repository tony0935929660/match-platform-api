using Microsoft.AspNetCore.Mvc;
using MatchPlatformApi.Enums;
using MatchPlatformApi.DTOs;
using MatchPlatformApi.Attributes;
using System.ComponentModel;
using System.Reflection;

namespace MatchPlatformApi.Controllers;

[ApiController]
[Route("api/enums")]
[Produces("application/json")]
public class EnumController : ControllerBase
{
    private readonly ILogger<EnumController> _logger;

    public EnumController(ILogger<EnumController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 取得所有運動類型及其有效級別
    /// </summary>
    /// <returns>運動類型列表</returns>
    [HttpGet("sports")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetSports()
    {
        try
        {
            var sports = Enum.GetValues<Sport>()
                .Select(sport => new SportInfoResponse(
                    Value: (int)sport,
                    Name: sport.ToString(),
                    DisplayName: GetEnumDescription(sport) ?? sport.ToString(),
                    ValidGrades: GetValidGrades(sport)
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = sports
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting sports enum");
            return StatusCode(500, new { message = "取得運動類型資訊時發生錯誤" });
        }
    }

    /// <summary>
    /// 取得所有地區（縣市）
    /// </summary>
    /// <returns>地區列表</returns>
    [HttpGet("areas")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetAreas()
    {
        try
        {
            var areas = Enum.GetValues<Area>()
                .Select(area => new AreaInfoResponse(
                    Value: (int)area,
                    Name: area.ToString(),
                    DisplayName: GetEnumDescription(area) ?? area.ToString()
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = areas
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting areas enum");
            return StatusCode(500, new { message = "取得地區資訊時發生錯誤" });
        }
    }

    /// <summary>
    /// 取得 Enum 的 Description
    /// </summary>
    private static string? GetEnumDescription(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field == null) return null;

        var attribute = field.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description;
    }

    /// <summary>
    /// 取得運動的有效級別列表
    /// </summary>
    private static float[] GetValidGrades(Sport sport)
    {
        var field = typeof(Sport).GetField(sport.ToString());
        if (field == null) return Array.Empty<float>();

        var attribute = field.GetCustomAttribute<ValidGradesAttribute>();
        return attribute?.Grades ?? Array.Empty<float>();
    }
}
