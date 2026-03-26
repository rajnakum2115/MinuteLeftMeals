using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using Microsoft.AspNetCore.Identity;
using MinuteLeftMeals.Services.Repositories;

namespace MinuteLeftMeals.Controllers
{
    [Authorize(Roles = "Seller")]
    public class PickupController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IReservationRepository _reservations;
        public PickupController(ApplicationDbContext db, IReservationRepository reservations)
        {
            _db = db;
            _reservations = reservations;
        }

        [HttpPost]
        public async Task<IActionResult> Verify(string qr)
        {
            if (string.IsNullOrWhiteSpace(qr)) return BadRequest();
            // Determine sellerId of current user
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var sellerId = await _db.Sellers.Where(s => s.UserId == userId).Select(s => (int?)s.Id).FirstOrDefaultAsync();
            if (!sellerId.HasValue) return Forbid();

            var res = await _db.Reservations.Include(r => r.Batch).FirstOrDefaultAsync(r => r.QrCodeValue == qr);
            if (res == null) return NotFound();
            if (res.Batch.SellerId != sellerId.Value) return Forbid();

            var now = DateTime.UtcNow;
            if (now > res.Batch.PickupWindowEndUtc)
            {
                res.Status = ReservationStatus.Expired;
                // Restock quantity since pickup failed due to expiry
                if (res.Batch != null)
                {
                    res.Batch.QuantityAvailable += res.Quantity;
                }
                _db.Pickups.Add(new Pickup { ReservationId = res.Id, FailedPickup = true });
                await _db.SaveChangesAsync();
                return BadRequest("Reservation pickup window expired.");
            }

            if (!res.ReadyForPickup)
            {
                return Forbid();
            }
            res.Status = ReservationStatus.Completed;
            _db.Pickups.Add(new Pickup { ReservationId = res.Id, PickedUpAtUtc = now, VerifiedBySeller = true });
            await _db.SaveChangesAsync();
            // return Ok();
            return Ok(new { success = true, message = "Pickup verified successfully." });

        }
    }
}


