using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public class BatchRepository : IBatchRepository
    {
        private readonly ApplicationDbContext _db;
        public BatchRepository(ApplicationDbContext db) => _db = db;

        public async Task<Batch?> GetByIdAsync(int batchId)
        {
            return await _db.Batches
                .Include(b => b.Item)
                .Include(b => b.Seller)
                .FirstOrDefaultAsync(b => b.Id == batchId);
        }

        public async Task<List<Batch>> GetActiveBatchesAsync(DateTime nowUtc)
        {
            return await _db.Batches
                .Where(b => b.StartTimeUtc <= nowUtc && b.EndTimeUtc >= nowUtc && b.QuantityAvailable > 0)
                .OrderBy(b => b.PickupWindowStartUtc)
                .ToListAsync();
        }

        public async Task<List<Batch>> GetActiveBatchesWithItemSellerAsync(DateTime nowUtc)
        {
            return await _db.Batches
                .Include(b => b.Item)
                .Include(b => b.Seller)
                .Where(b => b.StartTimeUtc <= nowUtc && b.EndTimeUtc >= nowUtc && b.QuantityAvailable > 0)
                .OrderBy(b => b.PickupWindowStartUtc)
                .ToListAsync();
        }
    }
}
