using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Controllers;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services.Repositories;
using Xunit;

namespace MinuteLeftMeals.Tests
{
    public class UnauthorizedControllerTests
    {
        private ApplicationDbContext CreateDb() => new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        [Fact]
        public async Task SellerController_VerifyPickup_Forbid_For_NonOwner()
        {
            var db = CreateDb();
            // Seller A owns reservation
            var sellerA = new Seller { Id = 1, UserId = "sellerA", BusinessName = "A", Latitude = 0, Longitude = 0 };
            var sellerB = new Seller { Id = 2, UserId = "sellerB", BusinessName = "B", Latitude = 0, Longitude = 0 };
            db.Sellers.AddRange(sellerA, sellerB);
            var item = new Item { Id = 1, Name = "Item", Price = 10m, SellerId = sellerA.Id };
            db.Items.Add(item);
            var batch = new Batch
            {
                Id = 1, SellerId = sellerA.Id, ItemId = item.Id, QuantityAvailable = 5,
                StartTimeUtc = DateTime.UtcNow.AddHours(-1), EndTimeUtc = DateTime.UtcNow.AddHours(1),
                PickupWindowStartUtc = DateTime.UtcNow.AddMinutes(-30), PickupWindowEndUtc = DateTime.UtcNow.AddMinutes(30),
                InitialDiscountPercent = 0.1m, FinalDiscountPercent = 0.2m, IncreaseIntervalMinutes = 10
            };
            db.Batches.Add(batch);
            var res = new Reservation
            {
                Id = 1, BatchId = batch.Id, BuyerId = "buyer", Quantity = 1, UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow, QrCodeValue = "QR-A", PaymentMode = "Pay at pickup",
                ReadyForPickup = true, Status = ReservationStatus.PendingPickup
            };
            db.Reservations.Add(res);
            db.SaveChanges();

            var repo = new ReservationRepository(db);
            var controller = new SellerController(db, repo);
            // Authenticate as Seller B (not owner)
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sellerB.UserId),
                new Claim(ClaimTypes.Role, "Seller")
            }, "TestAuth");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };

            var result = await controller.VerifyPickup("QR-A");
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task SellerController_MarkReady_NotFound_For_NonOwner()
        {
            var db = CreateDb();
            var sellerA = new Seller { Id = 1, UserId = "sellerA", BusinessName = "A", Latitude = 0, Longitude = 0 };
            var sellerB = new Seller { Id = 2, UserId = "sellerB", BusinessName = "B", Latitude = 0, Longitude = 0 };
            db.Sellers.AddRange(sellerA, sellerB);
            var item = new Item { Id = 1, Name = "Item", Price = 10m, SellerId = sellerA.Id };
            db.Items.Add(item);
            var batch = new Batch
            {
                Id = 1, SellerId = sellerA.Id, ItemId = item.Id, QuantityAvailable = 5,
                StartTimeUtc = DateTime.UtcNow.AddHours(-1), EndTimeUtc = DateTime.UtcNow.AddHours(1),
                PickupWindowStartUtc = DateTime.UtcNow.AddMinutes(-30), PickupWindowEndUtc = DateTime.UtcNow.AddMinutes(30),
                InitialDiscountPercent = 0.1m, FinalDiscountPercent = 0.2m, IncreaseIntervalMinutes = 10
            };
            db.Batches.Add(batch);
            var res = new Reservation { Id = 1, BatchId = batch.Id, BuyerId = "b", Quantity = 1, UnitPriceAtReservation = 8m, ReservedAtUtc = DateTime.UtcNow, QrCodeValue = "QR", PaymentMode = "Pay at pickup" };
            db.Reservations.Add(res);
            db.SaveChanges();

            var repo = new ReservationRepository(db);
            var controller = new SellerController(db, repo);
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sellerB.UserId),
                new Claim(ClaimTypes.Role, "Seller")
            }, "TestAuth");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };

            var result = await controller.MarkReady(res.Id);
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task PickupController_Verify_Forbid_For_NonOwner()
        {
            var db = CreateDb();
            var sellerA = new Seller { Id = 1, UserId = "sellerA", BusinessName = "A", Latitude = 0, Longitude = 0 };
            var sellerB = new Seller { Id = 2, UserId = "sellerB", BusinessName = "B", Latitude = 0, Longitude = 0 };
            db.Sellers.AddRange(sellerA, sellerB);
            var item = new Item { Id = 1, Name = "Item", Price = 10m, SellerId = sellerA.Id };
            db.Items.Add(item);
            var batch = new Batch
            {
                Id = 1, SellerId = sellerA.Id, ItemId = item.Id, QuantityAvailable = 5,
                StartTimeUtc = DateTime.UtcNow.AddHours(-1), EndTimeUtc = DateTime.UtcNow.AddHours(1),
                PickupWindowStartUtc = DateTime.UtcNow.AddMinutes(-30), PickupWindowEndUtc = DateTime.UtcNow.AddMinutes(30),
                InitialDiscountPercent = 0.1m, FinalDiscountPercent = 0.2m, IncreaseIntervalMinutes = 10
            };
            db.Batches.Add(batch);
            var res = new Reservation { Id = 1, BatchId = batch.Id, BuyerId = "b", Quantity = 1, UnitPriceAtReservation = 8m, ReservedAtUtc = DateTime.UtcNow, QrCodeValue = "QR-A", PaymentMode = "Pay at pickup", ReadyForPickup = true };
            db.Reservations.Add(res);
            db.SaveChanges();

            var repo = new ReservationRepository(db);
            var controller = new PickupController(db, repo);
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sellerB.UserId),
                new Claim(ClaimTypes.Role, "Seller")
            }, "TestAuth");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };

            var result = await controller.Verify("QR-A");
            Assert.IsType<ForbidResult>(result);
        }
    }
}
