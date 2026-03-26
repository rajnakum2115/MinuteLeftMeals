using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Controllers;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services;
using Xunit;

namespace MinuteLeftMeals.Tests
{
    public class ReservationControllerTests
    {
        private class FakeDiscountService : IDiscountService
        {
            public decimal GetDiscountPercentForNow(Batch batch, DateTime? nowUtc = null) => 0m;
            public decimal GetDiscountedPrice(decimal price, decimal discountPercent) => price;
        }

        private (ApplicationDbContext db, ReservationController controller, Reservation res, ApplicationUser sellerUser) Setup()
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new ApplicationDbContext(opts);

            var sellerUser = new ApplicationUser { Id = "seller-user-1", Email = "seller@example.com", PhoneNumber = "1234567890" };
            db.Users.Add(sellerUser);

            var seller = new Seller { Id = 1, UserId = sellerUser.Id, BusinessName = "Seller A", Latitude = 0, Longitude = 0 };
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

            var buyer = new ApplicationUser { Id = "buyer-1", Email = "buyer@example.com" };
            db.Users.Add(buyer);

            var res = new Reservation
            {
                Id = 99,
                BatchId = batch.Id,
                BuyerId = buyer.Id,
                Quantity = 1,
                UnitPriceAtReservation = 10m,
                ReservedAtUtc = DateTime.UtcNow,
                QrCodeValue = "QR-XYZ",
                PaymentMode = "Pay at pickup",
                ReadyForPickup = true,
                Status = ReservationStatus.PendingPickup
            };
            db.Reservations.Add(res);
            db.SaveChanges();

            var controller = new ReservationController(db, new FakeDiscountService());
            return (db, controller, res, sellerUser);
        }

        [Fact]
        public async Task Details_Sets_SellerPhone_And_QrText()
        {
            var (_, controller, res, sellerUser) = Setup();
            var result = await controller.Details(res.Id) as ViewResult;
            Assert.NotNull(result);
            Assert.IsType<Reservation>(result!.Model);
            Assert.Equal("1234567890", result.ViewData["SellerPhone"] as string);
            Assert.Equal("QR-XYZ", result.ViewData["QrText"] as string);
        }
    }
}
