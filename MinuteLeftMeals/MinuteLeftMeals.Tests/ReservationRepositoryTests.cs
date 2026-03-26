using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services.Repositories;

namespace MinuteLeftMeals.Tests
{
    public class ReservationRepositoryTests
    {
        private ApplicationDbContext CreateDb(string dbName)
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;
            return new ApplicationDbContext(opts);
        }

        private (ApplicationDbContext db, IReservationRepository repo, Seller seller, Batch batch, Reservation resReady, Reservation resNotReady) Seed(string dbName)
        {
            var db = CreateDb(dbName);

            var seller = new Seller { Id = 1, UserId = "seller-user-1", BusinessName = "Test Seller", Latitude = 0, Longitude = 0 };
            db.Sellers.Add(seller);

            var item = new Item { Id = 1, Name = "Item", Price = 10m, SellerId = seller.Id };
            db.Items.Add(item);

            var batch = new Batch
            {
                Id = 1,
                SellerId = seller.Id,
                ItemId = item.Id,
                QuantityAvailable = 5,
                StartTimeUtc = DateTime.UtcNow.AddHours(-1),
                EndTimeUtc = DateTime.UtcNow.AddHours(1),
                PickupWindowStartUtc = DateTime.UtcNow.AddMinutes(-30),
                PickupWindowEndUtc = DateTime.UtcNow.AddMinutes(30),
                InitialDiscountPercent = 0.10m,
                FinalDiscountPercent = 0.20m,
                IncreaseIntervalMinutes = 10
            };
            db.Batches.Add(batch);

            var resReady = new Reservation
            {
                Id = 1,
                BatchId = batch.Id,
                BuyerId = "buyer1",
                Quantity = 1,
                UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow,
                QrCodeValue = "QR-READY",
                PaymentMode = "Pay at pickup",
                ReadyForPickup = true,
                Status = ReservationStatus.PendingPickup
            };
            db.Reservations.Add(resReady);

            var resNotReady = new Reservation
            {
                Id = 2,
                BatchId = batch.Id,
                BuyerId = "buyer2",
                Quantity = 1,
                UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow,
                QrCodeValue = "QR-NOTREADY",
                PaymentMode = "Pay at pickup",
                ReadyForPickup = false,
                Status = ReservationStatus.PendingPickup
            };
            db.Reservations.Add(resNotReady);

            db.SaveChanges();
            var repo = new ReservationRepository(db);
            return (db, repo, seller, batch, resReady, resNotReady);
        }

        [Fact]
        public async Task MarkReady_Works_For_Owner_Seller()
        {
            var (db, repo, seller, batch, _, resNotReady) = Seed(nameof(MarkReady_Works_For_Owner_Seller));
            var ok = await repo.MarkReadyAsync(resNotReady.Id, seller.Id);
            Assert.True(ok);
            var updated = await db.Reservations.FindAsync(resNotReady.Id);
            Assert.True(updated!.ReadyForPickup);
        }

        [Fact]
        public async Task ValidateForCompletion_Returns_Ready_For_Owner()
        {
            var (_, repo, seller, _, resReady, _) = Seed(nameof(ValidateForCompletion_Returns_Ready_For_Owner));
            var (found, authorized, ready) = await repo.ValidateForCompletionAsync(resReady.QrCodeValue, seller.Id);
            Assert.True(found);
            Assert.True(authorized);
            Assert.True(ready);
        }

        [Fact]
        public async Task CompleteByQr_Completes_If_Ready_And_Owner()
        {
            var (db, repo, seller, _, resReady, _) = Seed(nameof(CompleteByQr_Completes_If_Ready_And_Owner));
            var ok = await repo.CompleteByQrAsync(resReady.QrCodeValue, seller.Id);
            Assert.True(ok);
            var updated = await db.Reservations.FindAsync(resReady.Id);
            Assert.Equal(ReservationStatus.Completed, updated!.Status);
            var pickup = db.Pickups.FirstOrDefault(p => p.ReservationId == resReady.Id);
            Assert.NotNull(pickup);
            Assert.True(pickup!.VerifiedBySeller);
        }

        [Fact]
        public async Task CompleteByQr_Fails_If_NotReady()
        {
            var (_, repo, seller, _, _, resNotReady) = Seed(nameof(CompleteByQr_Fails_If_NotReady));
            var ok = await repo.CompleteByQrAsync(resNotReady.QrCodeValue, seller.Id);
            Assert.False(ok);
        }
    }
}
