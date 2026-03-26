using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services
{
    // Background worker to auto-expire reservations older than 30 minutes
    public class ExpireReservationsService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<ExpireReservationsService> _logger;
        private readonly TimeSpan _ttl = TimeSpan.FromMinutes(30);

        public ExpireReservationsService(IServiceProvider services, ILogger<ExpireReservationsService> logger)
        {
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _services.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var cutoff = DateTime.UtcNow - _ttl;

                    // Find reservations that are still pending and older than cutoff
                    var toExpire = await db.Reservations
                        .Include(r => r.Batch)
                        .Where(r => r.Status == ReservationStatus.PendingPickup && r.ReadyMarkedAtUtc != null && r.ReadyMarkedAtUtc <= cutoff)
                        .ToListAsync(stoppingToken);

                    if (toExpire.Count > 0)
                    {
                        foreach (var r in toExpire)
                        {
                            // Mark expired and restock the batch quantity
                            r.Status = ReservationStatus.Expired;
                            if (r.Batch != null)
                            {
                                r.Batch.QuantityAvailable += r.Quantity;
                            }
                            // Also record a failed pickup if not already recorded
                            var hasPickup = await db.Pickups.AnyAsync(p => p.ReservationId == r.Id, stoppingToken);
                            if (!hasPickup)
                            {
                                db.Pickups.Add(new Models.Pickup
                                {
                                    ReservationId = r.Id,
                                    FailedPickup = true
                                });
                            }
                        }
                        await db.SaveChangesAsync(stoppingToken);
                        _logger.LogInformation("Expired {Count} reservations older than {TTL}.", toExpire.Count, _ttl);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while expiring reservations");
                }

                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}
