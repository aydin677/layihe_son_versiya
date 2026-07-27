using Eiphorus.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.Services;

/// <summary>
/// ASP.NET Core BackgroundService that periodically sweeps expired SeatHolds.
///
/// Interval: configurable via SeatHold:CleanupIntervalSeconds (default 30 s).
///
/// On each tick it calls ISeatRealtimeService.ExpireAllHoldsAsync() which:
///   1. Finds unconfirmed holds with ExpiresAtUtc &lt;= UtcNow
///   2. Resets Seat.Status to Available
///   3. Deletes the SeatHold record
///   4. Broadcasts SeatStatusChanged to connected SignalR clients
///
/// ISeatRealtimeService is scoped (DbContext dependency), so we resolve it
/// from a new scope on every tick rather than injecting it directly into
/// the singleton hosted service.
/// </summary>
public sealed class SeatHoldCleanupService : BackgroundService
{
    private readonly IServiceProvider            _services;
    private readonly ILogger<SeatHoldCleanupService> _logger;
    private readonly TimeSpan                    _interval;

    public SeatHoldCleanupService(
        IServiceProvider                 services,
        ILogger<SeatHoldCleanupService>  logger,
        IConfiguration config)
    {
        _services = services;
        _logger   = logger;

        var seconds = config.GetValue<int>("SeatHold:CleanupIntervalSeconds", 30);
        _interval   = TimeSpan.FromSeconds(seconds);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "SeatHoldCleanupService started. Interval: {Interval}s.",
            _interval.TotalSeconds);

        // Wait a short initial delay to let the application fully start up
        // before the first sweep (avoids hitting the DB before migrations run).
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break; // normal shutdown
            }
            catch (Exception ex)
            {
                // Log and continue — a single failure must not stop the service
                _logger.LogError(ex, "SeatHoldCleanupService sweep failed.");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("SeatHoldCleanupService stopped.");
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        // Create a fresh DI scope so we get a fresh DbContext and
        // ISeatRealtimeService instance (both are scoped services).
        await using var scope = _services.CreateAsyncScope();
        var seatService = scope.ServiceProvider
            .GetRequiredService<ISeatRealtimeService>();

        await seatService.ExpireAllHoldsAsync(ct);
    }
}
