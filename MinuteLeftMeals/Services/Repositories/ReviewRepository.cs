using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly ApplicationDbContext _db;
        public ReviewRepository(ApplicationDbContext db) => _db = db;

        public async Task<Dictionary<int, (double Avg, int Count)>> GetStatsForReservationsAsync(IEnumerable<int> reservationIds)
        {
            var ids = reservationIds.Distinct().ToArray();
            if (ids.Length == 0) return new();

            var grouped = await _db.Reviews
                .Where(r => ids.Contains(r.ReservationId))
                .GroupBy(r => r.ReservationId)
                .Select(g => new { ReservationId = g.Key, Avg = g.Average(x => x.Rating), Count = g.Count() })
                .ToListAsync();

            return grouped.ToDictionary(x => x.ReservationId, x => (x.Avg, x.Count));
        }

        public async Task<bool> AddOrUpdateReviewAsync(int reservationId, int rating, string? comment)
        {
            var existing = await _db.Reviews.FirstOrDefaultAsync(r => r.ReservationId == reservationId);
            if (existing == null)
            {
                _db.Reviews.Add(new Review
                {
                    ReservationId = reservationId,
                    Rating = rating,
                    Comment = comment,
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                existing.Rating = rating;
                existing.Comment = comment;
                // keep CreatedAtUtc as original, or add UpdatedAtUtc if needed later
            }
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
