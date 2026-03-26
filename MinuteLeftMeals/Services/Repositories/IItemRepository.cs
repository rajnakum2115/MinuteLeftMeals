using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public interface IItemRepository
    {
        Task<Item?> GetByIdAsync(int itemId);
        Task<List<Item>> GetBySellerAsync(int sellerId);
        Task<List<Item>> SearchAsync(string? query, int? sellerId = null);
    }
}
