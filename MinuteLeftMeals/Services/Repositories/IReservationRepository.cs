using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public interface IReservationRepository
    {
        Task<Reservation?> GetByIdWithRelationsAsync(int id);
        Task<Reservation?> GetByQrForSellerAsync(string qr, int sellerId);
        Task<bool> MarkReadyAsync(int reservationId, int sellerId);
        Task<bool> CompleteByQrAsync(string qr, int sellerId);
        Task<(bool Found, bool Authorized, bool Ready)> ValidateForCompletionAsync(string qr, int sellerId);
    }
}
