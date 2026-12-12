using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsFieldBooking.API.DTOs;
using SportsFieldBooking.Business.Services;

namespace SportsFieldBooking.API.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsRestController : ControllerBase
{
    private readonly IBookingService _bookingService;
    private readonly IPaymentService _paymentService;
    private readonly IReviewService _reviewService;

    public BookingsRestController(IBookingService bookingService, IPaymentService paymentService, IReviewService reviewService)
    {
        _bookingService = bookingService;
        _paymentService = paymentService;
        _reviewService = reviewService;
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyBookings()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bookings = await _bookingService.GetByUserAsync(userId);
        return Ok(bookings.Select(b =>
        {
            var latestPayment = b.Payments.OrderByDescending(p => p.PaymentId).FirstOrDefault();
            return new
            {
                b.BookingId,
                b.FieldId,
                FieldName = b.Field?.FieldName,
                b.BookingDate,
                StartTime = b.TimeSlot?.StartTime,
                EndTime = b.TimeSlot?.EndTime,
                b.Status,
                b.UnitPrice,
                b.DiscountAmount,
                b.TotalAmount,
                b.CreatedAt,
                PaymentStatus = latestPayment?.Status,
                PaymentMethod = latestPayment?.Method,
                OwnerBankName = b.Field?.Owner?.BankName,
                OwnerBankAccountNumber = b.Field?.Owner?.BankAccountNumber,
                OwnerBankAccountHolder = b.Field?.Owner?.BankAccountHolder
            };
        }));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetail(int id)
    {
        var booking = await _bookingService.GetDetailAsync(id);
        if (booking == null) return NotFound();

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!User.IsInRole("Admin") && booking.UserId != userId && booking.Field?.OwnerId != userId)
            return Forbid();

        return Ok(new
        {
            booking.BookingId,
            booking.UserId,
            CustomerName = booking.User?.FullName,
            booking.FieldId,
            FieldName = booking.Field?.FieldName,
            booking.BookingDate,
            StartTime = booking.TimeSlot?.StartTime,
            EndTime = booking.TimeSlot?.EndTime,
            booking.Status,
            booking.UnitPrice,
            booking.DiscountAmount,
            booking.PointsUsed,
            booking.TotalAmount,
            booking.Note,
            Payments = booking.Payments.Select(p => new { p.PaymentId, p.Method, p.Status, p.Amount, p.PaidAt })
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message, bookingIds) = await _bookingService.CreateBookingAsync(
            userId, req.FieldId, req.BookingDate, req.TimeSlotIds, req.PromoCode, req.Note);

        if (!success)
            return message.Contains("người khác đặt", StringComparison.OrdinalIgnoreCase)
                ? Conflict(new { message })
                : BadRequest(new { message });

        return StatusCode(StatusCodes.Status201Created, new { message, bookingIds });
    }

    [Authorize(Roles = "Owner,Admin")]
    [HttpGet("staff")]
    public async Task<IActionResult> GetForStaff([FromQuery] string? status)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        int? ownerFilter = User.IsInRole("Admin") ? null : userId;
        var list = await _bookingService.GetForStaffAsync(ownerFilter, status);
        return Ok(list.Select(b =>
        {
            var latestPayment = b.Payments.OrderByDescending(p => p.PaymentId).FirstOrDefault();
            return new
            {
                b.BookingId,
                b.FieldId,
                FieldName = b.Field?.FieldName,
                CustomerName = b.User?.FullName,
                CustomerEmail = b.User?.Email,
                b.BookingDate,
                StartTime = b.TimeSlot?.StartTime,
                EndTime = b.TimeSlot?.EndTime,
                b.Status,
                b.TotalAmount,
                PaymentStatus = latestPayment?.Status ?? "None",
                PaymentMethod = latestPayment?.Method ?? "-"
            };
        }));
    }

    [Authorize(Roles = "Owner,Admin")]
    [HttpPost("staff")]
    public async Task<IActionResult> StaffCreate([FromBody] StaffCreateBookingRequest req)
    {
        var staffId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message, bookingIds) = await _bookingService.CreateBookingAsync(
            req.CustomerUserId, req.FieldId, req.BookingDate, req.TimeSlotIds, req.PromoCode, req.Note, createdById: staffId);

        if (!success)
            return Conflict(new { message });

        if (req.CollectCashNow)
        {
            foreach (var bid in bookingIds)
            {
                await _paymentService.PayAsync(bid, req.CustomerUserId, "Cash");
                await _paymentService.ConfirmCashPaymentAsync(bid, staffId);
            }
        }

        return StatusCode(StatusCodes.Status201Created, new { message, bookingIds });
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isStaff = User.IsInRole("Owner") || User.IsInRole("Admin");
        var (success, message) = await _bookingService.CancelAsync(id, userId, isStaff);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [HttpPost("{id:int}/pay")]
    public async Task<IActionResult> Pay(int id, [FromBody] PayBookingRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _paymentService.PayAsync(id, userId, req.Method, req.PointsToUse);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Owner,Admin")]
    [HttpPost("{id:int}/confirm-cash")]
    public async Task<IActionResult> ConfirmCash(int id)
    {
        var staffId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _paymentService.ConfirmCashPaymentAsync(id, staffId);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Owner,Admin")]
    [HttpPost("{id:int}/reject-payment")]
    public async Task<IActionResult> RejectPayment(int id)
    {
        var staffId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _paymentService.RejectCashPaymentAsync(id, staffId);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [HttpPost("{id:int}/reviews")]
    public async Task<IActionResult> AddReview(int id, [FromBody] CreateReviewRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var (success, message) = await _reviewService.AddReviewAsync(id, userId, req.Rating, req.Comment);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }
}
