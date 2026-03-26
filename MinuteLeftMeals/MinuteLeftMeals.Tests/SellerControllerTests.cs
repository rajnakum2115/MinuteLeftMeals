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
    public class SellerControllerTests
    {
        private (ApplicationDbContext db, SellerController controller, Seller seller, Reservation res) SetupReadyOrder()
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            var db = new ApplicationDbContext(opts);

            var sellerUserId = "seller-user";
            var seller = new Seller { Id = 1, UserId = sellerUserId, BusinessName = "S", Latitude = 0, Longitude = 0 };
            db.Sellers.Add(seller);
            var item = new Item { Id = 1, Name = "Pizza", Price = 10m, SellerId = seller.Id };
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
            var res = new Reservation
            {
                Id = 10,
                BatchId = batch.Id,
                BuyerId = "buyer",
                Quantity = 1,
                UnitPriceAtReservation = 8m,
                ReservedAtUtc = DateTime.UtcNow,
                QrCodeValue = "QR-1",
                PaymentMode = "Pay at pickup",
                ReadyForPickup = true,
                Status = ReservationStatus.PendingPickup
            };
            db.Reservations.Add(res);
            db.SaveChanges();

            var repo = new ReservationRepository(db);
            var controller = new SellerController(db, repo);

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, sellerUserId),
                new Claim(ClaimTypes.Role, "Seller")
            }, "TestAuth");
            var user = new ClaimsPrincipal(identity);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
            controller.ControllerContext.HttpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";

            return (db, controller, seller, res);
        }

        [Fact]
        public async Task VerifyPickup_Completes_When_Ready_And_Owner()
        {
            var (db, controller, seller, res) = SetupReadyOrder();

            var result = await controller.VerifyPickup("QR-1");
            Assert.IsType<JsonResult>(result);

            var updated = await db.Reservations.FindAsync(res.Id);
            Assert.Equal(ReservationStatus.Completed, updated!.Status);
        }
    }
}
