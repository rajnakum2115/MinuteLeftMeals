using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Controllers;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services;
using MinuteLeftMeals.Services.Repositories;
using Xunit;

namespace MinuteLeftMeals.Tests
{
    public class OrderLifecycleTests
    {
        private class FakeDiscountService : IDiscountService
        {
            public decimal GetDiscountPercentForNow(Batch batch, DateTime? nowUtc = null) => 0m;
            public decimal GetDiscountedPrice(decimal price, decimal discountPercent) => price;
        }

        [Fact]
        public async Task Seller_MarkReady_Then_VerifyPickup_Completes_Order()
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new ApplicationDbContext(opts);

            // Seed seller, item, batch
            var sellerUserId = "seller-user-OL";
            var seller = new Seller { Id = 1, UserId = sellerUserId, BusinessName = "SellerOL", Latitude = 0, Longitude = 0 };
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
                InitialDiscountPercent = 0.1m,
                FinalDiscountPercent = 0.2m,
                IncreaseIntervalMinutes = 10
            };
            db.Batches.Add(batch);
            // Seed reservation not ready
            var reservation = new Reservation
            {
                Id = 100,
                BatchId = batch.Id,
                BuyerId = "buyer-ol",
                Quantity = 1,
                UnitPriceAtReservation = 10m,
                ReservedAtUtc = DateTime.UtcNow,
                QrCodeValue = "QR-OL",
                PaymentMode = "Pay at pickup",
                ReadyForPickup = false,
                Status = ReservationStatus.PendingPickup
            };
            db.Reservations.Add(reservation);
            db.SaveChanges();

            var repo = new ReservationRepository(db);

            // SellerController: mark ready
            var sellerController = new SellerController(db, repo);
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sellerUserId),
                new Claim(ClaimTypes.Role, "Seller")
            }, "TestAuth");
            sellerController.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
            var readyResult = await sellerController.MarkReady(reservation.Id);
            Assert.IsType<RedirectToActionResult>(readyResult);

            // Verify ReadyForPickup persisted
            var afterReady = await db.Reservations.FindAsync(reservation.Id);
            Assert.True(afterReady!.ReadyForPickup);

            // SellerController: verify pickup via QR
            sellerController.ControllerContext.HttpContext!.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            var verifyResult = await sellerController.VerifyPickup("QR-OL");
            Assert.IsType<JsonResult>(verifyResult);

            var afterVerify = await db.Reservations.FindAsync(reservation.Id);
            Assert.Equal(ReservationStatus.Completed, afterVerify!.Status);
            Assert.NotNull(db.Pickups.FirstOrDefault(p => p.ReservationId == reservation.Id));
        }
    }
}
