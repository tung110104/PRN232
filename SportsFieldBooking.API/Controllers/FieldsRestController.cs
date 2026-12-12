using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsFieldBooking.API.DTOs;
using SportsFieldBooking.Business.Services;
using SportsFieldBooking.DataAccess.Entities;

namespace SportsFieldBooking.API.Controllers;

[ApiController]
[Route("api/fields")]
public class FieldsRestController : ControllerBase
{
    private readonly IFieldService _fieldService;
    private readonly IPricingService _pricingService;
    private readonly IBookingService _bookingService;

    public FieldsRestController(IFieldService fieldService, IPricingService pricingService, IBookingService bookingService)
    {
        _fieldService = fieldService;
        _pricingService = pricingService;
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<ActionResult<List<FieldDto>>> Search(
        [FromQuery] string? keyword,
        [FromQuery] int? fieldTypeId,
        [FromQuery] string? province,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? minRating)
    {
        var fields = await _fieldService.SearchAsync(keyword, fieldTypeId, province, maxPrice, minRating);
        var result = fields.Select(f => new FieldDto(
            f.FieldId,
            f.FieldName,
            f.FieldTypeId,
            f.FieldType?.TypeName ?? "",
            f.OwnerId,
            f.Address,
            f.Ward,
            f.Province,
            f.PricePerHour,
            f.AcceptWalletPayment,
            f.CashbackPercent,
            f.Description,
            f.Status,
            f.Reviews.Any() ? Math.Round(f.Reviews.Average(r => r.Rating), 1) : 0,
            f.Reviews.Count,
            f.FieldImages.FirstOrDefault(i => i.IsPrimary)?.ImageUrl ?? f.FieldImages.FirstOrDefault()?.ImageUrl)).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetail(int id, [FromQuery] DateOnly? date)
    {
        var field = await _fieldService.GetDetailAsync(id);
        if (field == null) return NotFound();

        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var slotPrices = await _pricingService.GetSlotPricesAsync(field, targetDate);
        var bookedSlotIds = await _bookingService.GetBookedSlotIdsAsync(id, targetDate);

        return Ok(new
        {
            field.FieldId,
            field.FieldName,
            FieldType = field.FieldType?.TypeName,
            field.Address,
            field.Ward,
            field.Province,
            field.PricePerHour,
            field.AcceptWalletPayment,
            field.CashbackPercent,
            field.Description,
            field.Status,
            Images = field.FieldImages.Select(i => new { i.ImageId, i.ImageUrl, i.IsPrimary }),
            TimeSlots = field.TimeSlots.Select(s => new
            {
                s.TimeSlotId,
                s.StartTime,
                s.EndTime,
                Price = slotPrices.TryGetValue(s.TimeSlotId, out var p) ? p : field.PricePerHour,
                IsBooked = bookedSlotIds.Contains(s.TimeSlotId)
            }),
            Reviews = field.Reviews.Select(r => new
            {
                r.ReviewId,
                r.Rating,
                r.Comment,
                Reviewer = r.User?.FullName,
                r.CreatedAt
            })
        });
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetTypes() => Ok(await _fieldService.GetFieldTypesAsync());

    [HttpGet("provinces")]
    public async Task<IActionResult> GetProvinces() => Ok(await _fieldService.GetProvincesAsync());

    [Authorize(Roles = "Owner")]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyFields()
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var fields = await _fieldService.GetByOwnerAsync(ownerId);
        return Ok(fields.Select(f => new
        {
            f.FieldId,
            f.FieldName,
            f.FieldTypeId,
            FieldTypeName = f.FieldType?.TypeName,
            f.Address,
            f.Ward,
            f.Province,
            f.PricePerHour,
            f.AcceptWalletPayment,
            f.CashbackPercent,
            f.Status
        }));
    }

    [Authorize(Roles = "Owner")]
    [HttpGet("{fieldId:int}/timeslots")]
    public async Task<IActionResult> GetAllTimeSlots(int fieldId) =>
        Ok(await _pricingService.GetAllTimeSlotsAsync(fieldId));

    [Authorize(Roles = "Owner")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFieldRequest req)
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var field = new Field
        {
            FieldName = req.FieldName,
            FieldTypeId = req.FieldTypeId,
            OwnerId = ownerId,
            Address = req.Address,
            Ward = req.Ward,
            Province = req.Province,
            PricePerHour = req.PricePerHour,
            AcceptWalletPayment = req.AcceptWalletPayment,
            CashbackPercent = req.CashbackPercent,
            Description = req.Description,
            Status = "Active"
        };

        await _fieldService.CreateAsync(field);
        return CreatedAtAction(nameof(GetDetail), new { id = field.FieldId }, new { field.FieldId, field.FieldName });
    }

    [Authorize(Roles = "Owner")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateFieldRequest req)
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var existing = await _fieldService.GetDetailAsync(id);
        if (existing == null) return NotFound();
        if (existing.OwnerId != ownerId) return Forbid();

        existing.FieldName = req.FieldName;
        existing.FieldTypeId = req.FieldTypeId;
        existing.Address = req.Address;
        existing.Ward = req.Ward;
        existing.Province = req.Province;
        existing.PricePerHour = req.PricePerHour;
        existing.AcceptWalletPayment = req.AcceptWalletPayment;
        existing.CashbackPercent = req.CashbackPercent;
        existing.Description = req.Description;
        existing.Status = req.Status;

        await _fieldService.UpdateAsync(existing);
        return NoContent();
    }

    [Authorize(Roles = "Owner")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var existing = await _fieldService.GetDetailAsync(id);
        if (existing == null) return NotFound();
        if (existing.OwnerId != ownerId) return Forbid();

        var deleted = await _fieldService.DeleteAsync(id);
        return deleted ? NoContent() : BadRequest();
    }

    [Authorize(Roles = "Owner")]
    [HttpGet("{fieldId:int}/pricing-rules")]
    public async Task<IActionResult> GetPricingRules(int fieldId) =>
        Ok(await _pricingService.GetRulesAsync(fieldId));

    [Authorize(Roles = "Owner")]
    [HttpPost("{fieldId:int}/pricing-rules")]
    public async Task<IActionResult> AddPricingRule(int fieldId, [FromBody] AddPricingRuleRequest req)
    {
        var ownerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var field = await _fieldService.GetDetailAsync(fieldId);
        if (field == null) return NotFound();
        if (field.OwnerId != ownerId) return Forbid();

        var rule = new FieldPricingRule
        {
            FieldId = fieldId,
            RuleName = req.RuleName,
            StartTime = req.StartTime,
            EndTime = req.EndTime,
            DayType = req.DayType,
            StartMonth = req.StartMonth,
            EndMonth = req.EndMonth,
            Price = req.Price,
            Priority = req.Priority
        };
        var (success, message) = await _pricingService.AddRuleAsync(rule);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Owner")]
    [HttpDelete("{fieldId:int}/pricing-rules/{ruleId:int}")]
    public async Task<IActionResult> DeletePricingRule(int fieldId, int ruleId)
    {
        await _pricingService.DeleteRuleAsync(ruleId, fieldId);
        return NoContent();
    }

    [Authorize(Roles = "Owner")]
    [HttpPost("{fieldId:int}/timeslots")]
    public async Task<IActionResult> AddTimeSlot(int fieldId, [FromBody] AddTimeSlotRequest req)
    {
        var (success, message) = await _pricingService.AddTimeSlotAsync(fieldId, req.StartTime, req.EndTime);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Owner")]
    [HttpPatch("{fieldId:int}/timeslots/{slotId:int}/toggle")]
    public async Task<IActionResult> ToggleTimeSlot(int fieldId, int slotId)
    {
        var (success, message) = await _pricingService.ToggleTimeSlotAsync(slotId, fieldId);
        return success ? Ok(new { message }) : BadRequest(new { message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("golden-days")]
    public async Task<IActionResult> AddGoldenDay([FromBody] AddGoldenDayRequest req)
    {
        var day = new GoldenDay
        {
            FieldId = req.FieldId,
            Date = req.Date,
            Name = req.Name,
            PriceMultiplier = req.PriceMultiplier,
            PointsMultiplier = req.PointsMultiplier
        };
        var (success, message) = await _pricingService.AddGoldenDayAsync(day);
        return success ? StatusCode(StatusCodes.Status201Created, new { message }) : BadRequest(new { message });
    }
}
