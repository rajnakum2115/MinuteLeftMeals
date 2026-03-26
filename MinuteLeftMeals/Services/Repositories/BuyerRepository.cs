using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public class BuyerRepository : IBuyerRepository
    {
        private readonly ApplicationDbContext _db;
        public BuyerRepository(ApplicationDbContext db) => _db = db;

        public async Task<Buyer?> GetSnapshotByUserIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return null;
            return await _db.Buyers.FirstOrDefaultAsync(b => b.UserId == userId);
        }

        public async Task<ApplicationUser?> GetUserAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return null;
            return await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        }
    }
}
