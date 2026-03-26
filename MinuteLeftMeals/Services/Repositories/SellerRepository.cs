using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public class SellerRepository : ISellerRepository
    {
        private readonly ApplicationDbContext _db;
        public SellerRepository(ApplicationDbContext db) => _db = db;

        public async Task<Seller?> GetByUserIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return null;
            return await _db.Sellers.FirstOrDefaultAsync(s => s.UserId == userId);
        }

        public async Task<Seller?> GetByIdAsync(int sellerId)
        {
            return await _db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId);
        }

        public async Task<bool> OwnsReservationAsync(int sellerId, int reservationId)
        {
            return await _db.Reservations
                .Include(r => r.Batch)
                .AnyAsync(r => r.Id == reservationId && r.Batch.SellerId == sellerId);
        }
    }
}
