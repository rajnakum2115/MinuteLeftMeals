using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public interface ISellerRepository
    {
        Task<Seller?> GetByUserIdAsync(string userId);
        Task<bool> OwnsReservationAsync(int sellerId, int reservationId);
        Task<Seller?> GetByIdAsync(int sellerId);
    }
}
