using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public interface IReviewRepository
    {
        Task<Dictionary<int, (double Avg, int Count)>> GetStatsForReservationsAsync(IEnumerable<int> reservationIds);
        Task<bool> AddOrUpdateReviewAsync(int reservationId, int rating, string? comment);
    }
}
