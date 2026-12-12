using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsFieldBooking.API.DTOs;
using SportsFieldBooking.Business.Services;
using SportsFieldBooking.DataAccess.Entities;

namespace SportsFieldBooking.API.Controllers;

[ApiController]
[Route("api/promotions")]
[Authorize(Roles = "Owner,Admin")]
public class PromotionsRestController : ControllerBase
{
    private readonly IPromotionService _promoService;
    public PromotionsRestController(IPromotionService promoService) => _promoService = promoService;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        int? ownerFilter = User.IsInRole("Admin") ? null : userId;
        return Ok(await _promoService.GetAllAsync(ownerFilter));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePromotionRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var promo = new Promotion
        {
            Code = req.Code.Trim().ToUpperInvariant(),
            Description = req.Description,
            DiscountPercent = req.DiscountPercent,
            MaxDiscount = req.MaxDiscount,
            StartDate = req.StartDate,
            EndDate = req.EndDate,
            Quantity = req.Quantity,
            OwnerId = User.IsInRole("Admin") ? null : userId
        };
        var (success, message) = await _promoService.CreateAsync(promo);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }

    [HttpPatch("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id)
    {
        await _promoService.ToggleActiveAsync(id);
        return NoContent();
    }

    [HttpPost("{id:int}/send-email")]
    public async Task<IActionResult> SendEmail(int id, [FromBody] SendPromoEmailRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        int? ownerFilter = User.IsInRole("Admin") ? null : userId;
        var (success, message, sentCount) = await _promoService.SendPromotionEmailAsync(id, ownerFilter, req.UserIds);
        return success ? Ok(new { message, sentCount }) : BadRequest(new { message });
    }
}

[ApiController]
[Route("api/maintenance")]
[Authorize]
public class MaintenanceRestController : ControllerBase
{
    private readonly IMaintenanceService _maintenanceService;
    public MaintenanceRestController(IMaintenanceService maintenanceService) => _maintenanceService = maintenanceService;

    [Authorize(Roles = "Owner")]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy()
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _maintenanceService.GetByOwnerAsync(ownerId));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status) =>
        Ok(await _maintenanceService.GetAllForAdminAsync(status));

    [Authorize(Roles = "Owner")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMaintenanceRequest req)
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _maintenanceService.CreateAsync(ownerId, req.FieldId, req.Reason, req.StartDate, req.EndDate);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] MaintenanceDecisionRequest req)
    {
        var (success, message) = await _maintenanceService.ApproveAsync(id, req.AdminNote);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] MaintenanceDecisionRequest req)
    {
        var (success, message) = await _maintenanceService.RejectAsync(id, req.AdminNote);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }
}

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Owner,Admin")]
public class ReportsRestController : ControllerBase
{
    private readonly IReportService _reportService;
    public ReportsRestController(IReportService reportService) => _reportService = reportService;

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.Today);
        var start = from ?? end.AddDays(-30);
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        int? ownerFilter = User.IsInRole("Admin") ? null : userId;
        return Ok(await _reportService.GetSummaryAsync(start, end, ownerFilter));
    }
}

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class UsersRestController : ControllerBase
{
    private readonly IUserService _userService;
    public UsersRestController(IUserService userService) => _userService = userService;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _userService.GetAllAsync();
        return Ok(users.Select(u => new
        {
            u.UserId,
            u.FullName,
            u.Email,
            u.Phone,
            Role = u.Role?.RoleName,
            u.IsActive,
            u.Points,
            u.LifetimePoints,
            WalletBalance = u.Wallet?.Balance ?? 0
        }));
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/toggle-active")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        await _userService.ToggleActiveAsync(id);
        return NoContent();
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPut("{id:int}/admin")]
    public async Task<IActionResult> SetAdmin(int id, [FromQuery] bool grant)
    {
        var (success, message) = await _userService.SetAdminAsync(id, grant);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }
}
