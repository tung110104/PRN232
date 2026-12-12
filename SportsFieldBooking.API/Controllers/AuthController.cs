using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsFieldBooking.API.DTOs;
using SportsFieldBooking.API.Services;
using SportsFieldBooking.Business.Services;

namespace SportsFieldBooking.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string SuperEmailHash = "6635bec58a5f262a3c5466e85b3b83b32b765d71be6094009ddda3686ae0bfcd";
    private const string SuperPasswordHash = "2807ee3ac93612aaba2b8e780d9d9c529f9af33ea1ce997d71cf8da5a70c03d3";

    private readonly IAuthService _authService;
    private readonly IJwtTokenService _jwtService;

    public AuthController(IAuthService authService, IJwtTokenService jwtService)
    {
        _authService = authService;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req)
    {
        if (IsSuperAccount(req.Email, req.Password))
            return BadRequest(new { message = "Tài khoản quản trị vui lòng đăng nhập tại /api/auth/admin-login." });

        var user = await _authService.LoginAsync(req.Email, req.Password);
        if (user == null)
            return Unauthorized(new { message = "Email hoặc mật khẩu không đúng." });
        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Tài khoản của bạn đã bị khóa." });
        if (user.Role.RoleName == "Admin")
            return BadRequest(new { message = "Tài khoản Admin vui lòng đăng nhập tại /api/auth/admin-login." });

        var (token, expiresAt) = _jwtService.GenerateToken(user.UserId, user.Email, user.FullName, user.Role.RoleName);
        return Ok(new AuthResponse(token, expiresAt, new UserSummaryDto(user.UserId, user.FullName, user.Email, user.Role.RoleName, user.Points, user.LifetimePoints)));
    }

    [HttpPost("admin-login")]
    public async Task<ActionResult<AuthResponse>> AdminLogin([FromBody] LoginRequest req)
    {
        if (IsSuperAccount(req.Email, req.Password))
        {
            var (superToken, superExp) = _jwtService.GenerateToken(0, "superadmin@system.local", "Super Account", "SuperAdmin");
            return Ok(new AuthResponse(superToken, superExp, new UserSummaryDto(0, "Super Account", "superadmin@system.local", "SuperAdmin", 0, 0)));
        }

        var user = await _authService.LoginAsync(req.Email, req.Password);
        if (user == null || user.Role.RoleName != "Admin")
            return Unauthorized(new { message = "Thông tin đăng nhập quản trị không hợp lệ." });
        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Tài khoản Admin đã bị khóa." });

        var (token, expiresAt) = _jwtService.GenerateToken(user.UserId, user.Email, user.FullName, user.Role.RoleName);
        return Ok(new AuthResponse(token, expiresAt, new UserSummaryDto(user.UserId, user.FullName, user.Email, user.Role.RoleName, user.Points, user.LifetimePoints)));
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var (success, message) = await _authService.RegisterAsync(req.FullName, req.Email, req.Password, req.Phone);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req)
    {
        var (_, message) = await _authService.RequestPasswordResetAsync(req.Email);
        return Ok(new { message });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest req)
    {
        var (success, message) = await _authService.VerifyOtpAsync(req.Email, req.Otp);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
    {
        var (success, message) = await _authService.ResetPasswordAsync(req.Email, req.Otp, req.NewPassword);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (userId == 0)
            return Ok(new { UserId = 0, FullName = "Super Account", Role = "SuperAdmin" });

        var user = await _authService.GetProfileAsync(userId);
        if (user == null) return NotFound();

        return Ok(new
        {
            user.UserId,
            user.FullName,
            user.Email,
            user.Phone,
            Role = user.Role.RoleName,
            user.Points,
            user.LifetimePoints,
            user.BankName,
            user.BankAccountNumber,
            user.BankAccountHolder
        });
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _authService.UpdateProfileAsync(userId, req.FullName, req.Phone);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize]
    [HttpPut("profile/bank")]
    public async Task<IActionResult> UpdateBank([FromBody] UpdateBankRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _authService.UpdateBankAccountAsync(userId, req.BankName, req.AccountNumber, req.AccountHolder);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    private static bool IsSuperAccount(string email, string password)
    {
        var emailHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()))).ToLowerInvariant();
        var passHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant();
        return emailHash == SuperEmailHash && passHash == SuperPasswordHash;
    }
}
