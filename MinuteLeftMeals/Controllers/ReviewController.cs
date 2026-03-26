using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services.Repositories;

namespace MinuteLeftMeals.Controllers
{
    [Authorize(Roles = "Buyer")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IReviewRepository _reviews;
        public ReviewController(ApplicationDbContext db, IReviewRepository reviews)
        {
            _db = db;
            _reviews = reviews;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int reservationId)
        {
            var reservation = await _db.Reservations.Include(r => r.Batch).ThenInclude(b => b.Item)
                .FirstOrDefaultAsync(r => r.Id == reservationId);
            if (reservation == null || reservation.Status != ReservationStatus.Completed)
            {
                return BadRequest("Only completed reservations can be reviewed.");
            }
            return View(new Review { ReservationId = reservationId });
        }

        [HttpPost]
        public async Task<IActionResult> Create(Review review)
        {
            var reservation = await _db.Reservations.FirstOrDefaultAsync(r => r.Id == review.ReservationId);
            if (reservation == null || reservation.Status != ReservationStatus.Completed)
            {
                return BadRequest("Only completed reservations can be reviewed.");
            }
            review.CreatedAtUtc = DateTime.UtcNow;
            await _reviews.AddOrUpdateReviewAsync(review.ReservationId, review.Rating, review.Comment);
            return RedirectToAction("Details", "Reservation", new { id = review.ReservationId });
        }
    }
}


