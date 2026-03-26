using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services.Repositories
{
    public class ReservationRepository : IReservationRepository
    {
        private readonly ApplicationDbContext _db;
        public ReservationRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<Reservation?> GetByIdWithRelationsAsync(int id)
        {
            return await _db.Reservations
                .Include(r => r.Buyer)
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<Reservation?> GetByQrForSellerAsync(string qr, int sellerId)
        {
            if (string.IsNullOrWhiteSpace(qr)) return null;
            return await _db.Reservations
                .Include(r => r.Batch)
                .FirstOrDefaultAsync(r => r.QrCodeValue == qr && r.Batch.SellerId == sellerId);
        }
        public async Task<bool> MarkReadyAsync(int reservationId, int sellerId)
        {
            var res = await _db.Reservations.Include(r => r.Batch).FirstOrDefaultAsync(r => r.Id == reservationId && r.Batch.SellerId == sellerId);
            if (res == null) return false;
            res.ReadyForPickup = true;
            res.ReadyMarkedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Found, bool Authorized, bool Ready)> ValidateForCompletionAsync(string qr, int sellerId)
        {
            var res = await _db.Reservations.Include(r => r.Batch).FirstOrDefaultAsync(r => r.QrCodeValue == qr);
            if (res == null) return (false, false, false);
            return (true, true, res.ReadyForPickup);
        }

        public async Task<bool> CompleteByQrAsync(string qr, int sellerId)
        {
            var res = await _db.Reservations
                .Include(r => r.Batch)
                .FirstOrDefaultAsync(r => r.QrCodeValue == qr && r.Batch.SellerId == sellerId);
            if (res == null) return false;
            if (!res.ReadyForPickup) return false;

            if (res.Status != ReservationStatus.Completed)
            {
                res.Status = ReservationStatus.Completed;
                var pickup = await _db.Pickups.FirstOrDefaultAsync(p => p.ReservationId == res.Id);
                if (pickup == null)
                {
                    pickup = new Pickup { ReservationId = res.Id, PickedUpAtUtc = DateTime.UtcNow, VerifiedBySeller = true, FailedPickup = false };
                    _db.Pickups.Add(pickup);
                }
                else
                {
                    pickup.PickedUpAtUtc = DateTime.UtcNow;
                    pickup.VerifiedBySeller = true;
                    pickup.FailedPickup = false;
                }
                await _db.SaveChangesAsync();
            }
            return true;
        }
    }
}
