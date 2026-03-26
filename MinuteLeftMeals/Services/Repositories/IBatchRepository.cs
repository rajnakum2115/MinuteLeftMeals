using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public interface IBatchRepository
    {
        Task<Batch?> GetByIdAsync(int batchId);
        Task<List<Batch>> GetActiveBatchesAsync(DateTime nowUtc);
        Task<List<Batch>> GetActiveBatchesWithItemSellerAsync(DateTime nowUtc);
    }
}
