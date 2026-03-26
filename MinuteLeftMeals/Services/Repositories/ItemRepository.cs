using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public class ItemRepository : IItemRepository
    {
        private readonly ApplicationDbContext _db;
        public ItemRepository(ApplicationDbContext db) => _db = db;

        public async Task<Item?> GetByIdAsync(int itemId)
        {
            return await _db.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        }

        public async Task<List<Item>> GetBySellerAsync(int sellerId)
        {
            return await _db.Items.Where(i => i.SellerId == sellerId)
                .OrderBy(i => i.Name)
                .ToListAsync();
        }

        public async Task<List<Item>> SearchAsync(string? query, int? sellerId = null)
        {
            var q = _db.Items.AsQueryable();
            if (sellerId.HasValue)
                q = q.Where(i => i.SellerId == sellerId.Value);
            if (!string.IsNullOrWhiteSpace(query))
                q = q.Where(i => i.Name.Contains(query));
            return await q.OrderBy(i => i.Name).ToListAsync();
        }
    }
}
