using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public interface IBuyerRepository
    {
        Task<Buyer?> GetSnapshotByUserIdAsync(string userId);
        Task<ApplicationUser?> GetUserAsync(string userId);
    }
}
