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
    public class PickupControllerTests
    {
        private (ApplicationDbContext db, PickupController controller, Seller seller, Reservation resReady, Reservation resNotReady, Reservation resExpired) Setup()
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new ApplicationDbContext(opts);

            var sellerUserId = "seller-user";
            var seller = new Seller { Id = 1, UserId = sellerUserId, BusinessName = "S", Latitude = 0, Longitude = 0 };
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

            var resReady = new Reservation
            {
                Id = 10, BatchId = batch.Id, BuyerId = "b1", Quantity = 1, UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow, QrCodeValue = "QR-READY", PaymentMode = "Pay at pickup",
                ReadyForPickup = true, Status = ReservationStatus.PendingPickup
            };
            var resNotReady = new Reservation
            {
                Id = 11, BatchId = batch.Id, BuyerId = "b2", Quantity = 1, UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow, QrCodeValue = "QR-NOTREADY", PaymentMode = "Pay at pickup",
                ReadyForPickup = false, Status = ReservationStatus.PendingPickup
            };
            var expiredBatch = new Batch
            {
                Id = 2,
                SellerId = seller.Id,
                ItemId = item.Id,
                QuantityAvailable = 5,
                StartTimeUtc = DateTime.UtcNow.AddHours(-2),
                EndTimeUtc = DateTime.UtcNow.AddHours(-1),
                PickupWindowStartUtc = DateTime.UtcNow.AddHours(-2),
                PickupWindowEndUtc = DateTime.UtcNow.AddMinutes(-1),
                InitialDiscountPercent = 0.1m,
                FinalDiscountPercent = 0.2m,
                IncreaseIntervalMinutes = 10
            };
            db.Batches.Add(expiredBatch);
            var resExpired = new Reservation
            {
                Id = 12, BatchId = expiredBatch.Id, BuyerId = "b3", Quantity = 1, UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow.AddHours(-2), QrCodeValue = "QR-EXPIRED", PaymentMode = "Pay at pickup",
                ReadyForPickup = true, Status = ReservationStatus.PendingPickup
            };
            db.Reservations.AddRange(resReady, resNotReady, resExpired);
            db.SaveChanges();

            var repo = new ReservationRepository(db);
            var controller = new PickupController(db, repo);

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sellerUserId),
                new Claim(ClaimTypes.Role, "Seller")
            }, "TestAuth");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };

            return (db, controller, seller, resReady, resNotReady, resExpired);
        }

        [Fact]
        public async Task Verify_Succeeds_For_Owner_Ready()
        {
            var (db, controller, seller, resReady, _, _) = Setup();
            var result = await controller.Verify("QR-READY");
            Assert.IsType<OkResult>(result);
            var updated = await db.Reservations.FindAsync(resReady.Id);
            Assert.Equal(ReservationStatus.Completed, updated!.Status);
        }

        [Fact]
        public async Task Verify_Forbids_When_NotReady()
        {
            var (db, controller, _, _, resNotReady, _) = Setup();
            var result = await controller.Verify("QR-NOTREADY");
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Verify_BadRequest_When_Expired()
        {
            var (db, controller, _, _, _, resExpired) = Setup();
            var result = await controller.Verify("QR-EXPIRED");
            Assert.IsType<BadRequestObjectResult>(result);
            var updated = await db.Reservations.FindAsync(resExpired.Id);
            Assert.Equal(ReservationStatus.Expired, updated!.Status);
        }
    }
}
