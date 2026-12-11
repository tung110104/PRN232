using System.ComponentModel.DataAnnotations;

namespace SportsFieldBooking.API.DTOs;

// ==================== AUTH & PROFILE ====================
public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record RegisterRequest(
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    string? Phone);

public record ForgotPasswordRequest([Required, EmailAddress] string Email);
public record VerifyOtpRequest([Required, EmailAddress] string Email, [Required, StringLength(6, MinimumLength = 6)] string Otp);
public record ResetPasswordRequest([Required, EmailAddress] string Email, [Required] string Otp, [Required, MinLength(6)] string NewPassword);

public record AuthResponse(string AccessToken, DateTime ExpiresAt, UserSummaryDto User);
public record UserSummaryDto(int UserId, string FullName, string Email, string Role, int Points, int LifetimePoints);

public record UpdateProfileRequest([Required, StringLength(100)] string FullName, string? Phone);
public record UpdateBankRequest(string? BankName, string? AccountNumber, string? AccountHolder);

// ==================== FIELDS & PRICING ====================
public record FieldDto(
    int FieldId,
    string FieldName,
    int FieldTypeId,
    string FieldTypeName,
    int OwnerId,
    string Address,
    string Ward,
    string Province,
    decimal PricePerHour,
    bool AcceptWalletPayment,
    int CashbackPercent,
    string? Description,
    string Status,
    double AverageRating,
    int ReviewCount,
    string? ImageUrl);

public record CreateFieldRequest(
    [Required, StringLength(150)] string FieldName,
    [Required] int FieldTypeId,
    [Required] string Address,
    [Required] string Ward,
    [Required] string Province,
    [Range(1000, 100000000)] decimal PricePerHour,
    bool AcceptWalletPayment,
    [Range(0, 50)] int CashbackPercent,
    string? Description);

public record UpdateFieldRequest(
    [Required, StringLength(150)] string FieldName,
    [Required] int FieldTypeId,
    [Required] string Address,
    [Required] string Ward,
    [Required] string Province,
    [Range(1000, 100000000)] decimal PricePerHour,
    bool AcceptWalletPayment,
    [Range(0, 50)] int CashbackPercent,
    string? Description,
    string Status = "Active");

public record AddPricingRuleRequest(
    string? RuleName,
    [Required] TimeOnly StartTime,
    [Required] TimeOnly EndTime,
    [Required] string DayType,
    int? StartMonth,
    int? EndMonth,
    [Range(1000, 100000000)] decimal Price,
    int Priority = 1);

public record AddTimeSlotRequest([Required] TimeOnly StartTime, [Required] TimeOnly EndTime);

public record AddGoldenDayRequest(
    int? FieldId,
    [Required] DateOnly Date,
    [Required, StringLength(100)] string Name,
    [Range(0.1, 10)] decimal PriceMultiplier = 1.5m,
    [Range(1, 10)] int PointsMultiplier = 2);

// ==================== BOOKINGS & PAYMENTS ====================
public record CreateBookingRequest(
    [Required] int FieldId,
    [Required] DateOnly BookingDate,
    [Required, MinLength(1)] List<int> TimeSlotIds,
    string? PromoCode,
    string? Note);

public record StaffCreateBookingRequest(
    [Required] int CustomerUserId,
    [Required] int FieldId,
    [Required] DateOnly BookingDate,
    [Required, MinLength(1)] List<int> TimeSlotIds,
    string? PromoCode,
    string? Note,
    bool CollectCashNow = false);

public record PayBookingRequest(
    [Required] string Method,
    [Range(0, int.MaxValue)] int PointsToUse = 0);

public record CreateReviewRequest(
    [Range(1, 5)] int Rating,
    string? Comment);

// ==================== WALLET & POINTS ====================
public record DepositRequest([Range(10000, 100000000)] decimal Amount);
public record RedeemVoucherRequest([Range(0, 2)] int OptionIndex);
public record WalletAdjustRequest([Required] decimal Amount, [Required] string Reason);
public record PointAdjustRequest([Required] int Points, [Required] string Reason);

// ==================== PROMOTIONS & MAINTENANCE ====================
public record CreatePromotionRequest(
    [Required, StringLength(50)] string Code,
    string? Description,
    [Range(1, 100)] int DiscountPercent,
    [Range(0, 100000000)] decimal MaxDiscount,
    [Required] DateOnly StartDate,
    [Required] DateOnly EndDate,
    [Range(1, 100000)] int Quantity);

public record SendPromoEmailRequest(List<int>? UserIds);

public record CreateMaintenanceRequest(
    [Required] int FieldId,
    [Required] string Reason,
    [Required] DateOnly StartDate,
    [Required] DateOnly EndDate);

public record MaintenanceDecisionRequest(string? AdminNote);
