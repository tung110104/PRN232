using SportsFieldBooking.Business.Services;

namespace SportsFieldBooking.API.Services;

/// <summary>
/// Background service tu dong kiem tra moi 1 phut de huy cac booking Pending qua 10 phut chua thanh toan,
/// tra lai khung gio trong cho khach khac dat. Cac don da gui thanh toan (cho Owner duyet) van duoc giu san.
/// </summary>
public class ExpiredBookingCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredBookingCleanupService> _logger;

    public ExpiredBookingCleanupService(IServiceScopeFactory scopeFactory, ILogger<ExpiredBookingCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                var cancelled = await bookingService.CancelExpiredUnpaidBookingsAsync();
                await bookingService.CompletePastBookingsAsync();
                if (cancelled > 0)
                    _logger.LogInformation("Auto-cancelled {Count} expired unpaid booking(s).", cancelled);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error while cleaning up expired unpaid bookings.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
