using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsFieldBooking.API.DTOs;
using SportsFieldBooking.Business.Services;

namespace SportsFieldBooking.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WalletController : ControllerBase
{
    private readonly IWalletService _walletService;
    private readonly IPointService _pointService;
    private readonly IAuthService _authService;
    private readonly IBookingService _bookingService;

    public WalletController(IWalletService walletService, IPointService pointService, IAuthService authService, IBookingService bookingService)
    {
        _walletService = walletService;
        _pointService = pointService;
        _authService = authService;
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyWallet()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _bookingService.CompletePastBookingsAsync();
        var wallet = await _walletService.GetOrCreateAsync(userId);
        var user = await _authService.GetProfileAsync(userId);

        return Ok(new
        {
            wallet.WalletId,
            wallet.Balance,
            wallet.IsLocked,
            wallet.UpdatedAt,
            Points = user?.Points ?? 0,
            LifetimePoints = user?.LifetimePoints ?? 0
        });
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _walletService.GetTransactionsAsync(userId));
    }

    [HttpGet("points/history")]
    public async Task<IActionResult> GetPointHistory()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _pointService.GetHistoryAsync(userId));
    }

    [HttpPost("deposit")]
    public async Task<IActionResult> Deposit([FromBody] DepositRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _walletService.DepositAsync(userId, req.Amount);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [HttpPost("redeem-voucher")]
    public async Task<IActionResult> RedeemVoucher([FromBody] RedeemVoucherRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _pointService.RedeemVoucherAsync(userId, req.OptionIndex);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/users/{userId:int}/adjust-wallet")]
    public async Task<IActionResult> AdjustWallet(int userId, [FromBody] WalletAdjustRequest req)
    {
        var (success, message) = await _walletService.AdjustAsync(userId, req.Amount, req.Reason);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("admin/{walletId:int}/toggle-lock")]
    public async Task<IActionResult> ToggleLock(int walletId)
    {
        await _walletService.ToggleLockAsync(walletId);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/users/{userId:int}/adjust-points")]
    public async Task<IActionResult> AdjustPoints(int userId, [FromBody] PointAdjustRequest req)
    {
        var (success, message) = await _pointService.AdjustAsync(userId, req.Points, req.Reason);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }
}
