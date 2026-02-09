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

    [HttpGet("billing-units")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetBillingUnits()
    {
        try
        {
            var billingUnits = Enum.GetValues<BillingUnit>()
                .Select(unit => new BillingUnitInfoResponse(
                    Value: (int)unit,
                    Name: unit.ToString(),
                    DisplayName: GetEnumDescription(unit) ?? unit.ToString()
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = billingUnits
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting billing units enum");
            return StatusCode(500, new { message = "取得計費單位資訊時發生錯誤" });
        }
    }

    [HttpGet("roles")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetRoles()
    {
        try
        {
            var roles = Enum.GetValues<Role>()
                .Select(role => new RoleInfoResponse(
                    Value: (int)role,
                    Name: role.ToString(),
                    DisplayName: GetEnumDescription(role) ?? role.ToString()
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = roles
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting roles enum");
            return StatusCode(500, new { message = "取得角色資訊時發生錯誤" });
        }
    }

    [HttpGet("merchant-statuses")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetMerchantStatuses()
    {
        try
        {
            var statuses = Enum.GetValues<MerchantStatus>()
                .Select(status => new MerchantStatusInfoResponse(
                    Value: (int)status,
                    Name: status.ToString(),
                    DisplayName: GetEnumDescription(status) ?? status.ToString()
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = statuses
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting merchant statuses enum");
            return StatusCode(500, new { message = "取得商家狀態資訊時發生錯誤" });
        }
    }

    [HttpGet("group-roles")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetGroupRoles()
    {
        try
        {
            var groupRoles = Enum.GetValues<GroupRole>()
                .Select(role => new GroupRoleInfoResponse(
                    Value: (int)role,
                    Name: role.ToString(),
                    DisplayName: GetEnumDescription(role) ?? role.ToString()
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = groupRoles
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting group roles enum");
            return StatusCode(500, new { message = "取得球團角色資訊時發生錯誤" });
        }
    }

    [HttpGet("payment-types")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetPaymentTypes()
    {
        try
        {
            var paymentTypes = Enum.GetValues<PaymentType>()
                .Select(type => new PaymentTypeInfoResponse(
                    Value: (int)type,
                    Name: type.ToString(),
                    DisplayName: GetEnumDescription(type) ?? type.ToString()
                ))
                .ToList();

            return Ok(new
            {
                success = true,
                data = paymentTypes
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment types enum");
            return StatusCode(500, new { message = "取得繳費類型資訊時發生錯誤" });
        }
    }

    [HttpGet("unpaid-status")]
    public ActionResult<IEnumerable<object>> UnpaidStatusList()
    {
        var values = Enum.GetValues(typeof(UnpaidStatus))
            .Cast<UnpaidStatus>()
            .Select(e => new { Id = (int)e, Name = e.ToString() });
        return Ok(values);
    }

    private static string? GetEnumDescription(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field == null) return null;

        var attribute = field.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description;
    }

    private static float[] GetValidGrades(Sport sport)
    {
        var field = typeof(Sport).GetField(sport.ToString());
        if (field == null) return Array.Empty<float>();

        var attribute = field.GetCustomAttribute<ValidGradesAttribute>();
        return attribute?.Grades ?? Array.Empty<float>();
    }
}
