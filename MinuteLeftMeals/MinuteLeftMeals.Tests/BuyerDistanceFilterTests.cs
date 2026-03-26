using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MinuteLeftMeals.Controllers;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services;
using Xunit;

namespace MinuteLeftMeals.Tests
{
    public class BuyerDistanceFilterTests
    {
        private static (ApplicationDbContext db, BuyerController controller, double lat0, double lon0) Setup()
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new ApplicationDbContext(opts);

            // Reference point (roughly 0,0)
            double lat0 = 0.0;
            double lon0 = 0.0;

            // Helper to place seller ~D km north (1 deg lat ~ 111 km)
            double DegLat(double km) => km / 111.0;

            // Create sellers at approx 2km, 5km, 10km, 15km north
            var sellers = new[]
            {
                new Seller { Id = 1, UserId = "s1", BusinessName = "S2", Latitude = lat0 + DegLat(2), Longitude = lon0 },
                new Seller { Id = 2, UserId = "s2", BusinessName = "S5", Latitude = lat0 + DegLat(5), Longitude = lon0 },
                new Seller { Id = 3, UserId = "s3", BusinessName = "S10", Latitude = lat0 + DegLat(10), Longitude = lon0 },
                new Seller { Id = 4, UserId = "s4", BusinessName = "S15", Latitude = lat0 + DegLat(15), Longitude = lon0 },
            };
            db.Sellers.AddRange(sellers);

            int itemId = 1;
            int batchId = 1;
            var now = DateTime.UtcNow;
            foreach (var s in sellers)
            {
                var item = new Item { Id = itemId++, SellerId = s.Id, Name = $"Item{s.BusinessName}", Price = 10m };
                db.Items.Add(item);
                var batch = new Batch
                {
                    Id = batchId++,
                    SellerId = s.Id,
                    ItemId = item.Id,
                    QuantityAvailable = 5,
                    StartTimeUtc = now.AddHours(-1),
                    EndTimeUtc = now.AddHours(1),
                    PickupWindowStartUtc = now.AddMinutes(-30),
                    PickupWindowEndUtc = now.AddMinutes(30),
                    InitialDiscountPercent = 0.1m,
                    FinalDiscountPercent = 0.2m,
                    IncreaseIntervalMinutes = 10
                };
                db.Batches.Add(batch);
            }
            db.SaveChanges();

            IGeoFilterService geo = new GeoFilterService();
            var config = new ConfigurationBuilder().Build();
            var controller = new BuyerController(db, geo, config);

            return (db, controller, lat0, lon0);
        }

        [Fact]
        public async Task Sellers_Filters_Within_2km()
        {
            var (db, controller, lat0, lon0) = Setup();
            var result = await controller.Sellers(lat0, lon0, distanceKm: 2) as ViewResult;
            Assert.NotNull(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Batch>>(result!.Model);
            // Should include only the ~2km seller
            Assert.Single(model);
            Assert.All(model, b => Assert.Equal(1, b.SellerId));
        }

        [Fact]
        public async Task Sellers_Filters_Within_5km()
        {
            var (db, controller, lat0, lon0) = Setup();
            var result = await controller.Sellers(lat0, lon0, distanceKm: 5) as ViewResult;
            Assert.NotNull(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Batch>>(result!.Model);
            var sellerIds = model.Select(b => b.SellerId).Distinct().OrderBy(x => x).ToList();
            Assert.Equal(new List<int> { 1, 2 }, sellerIds);
        }

        [Fact]
        public async Task Sellers_Filters_Within_10km()
        {
            var (db, controller, lat0, lon0) = Setup();
            var result = await controller.Sellers(lat0, lon0, distanceKm: 10) as ViewResult;
            Assert.NotNull(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Batch>>(result!.Model);
            var sellerIds = model.Select(b => b.SellerId).Distinct().OrderBy(x => x).ToList();
            Assert.Equal(new List<int> { 1, 2, 3 }, sellerIds);
            // Ensure 15km seller excluded
            Assert.DoesNotContain(4, sellerIds);
        }
    }
}
