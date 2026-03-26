using System;
using MinuteLeftMeals.Models;
using Xunit;

namespace MinuteLeftMeals.Tests
{
    public class BatchDiscountTests
    {
        private Batch MakeBatch(DateTime start, DateTime end, int intervalMinutes = 60,
            decimal initial = 0.10m, decimal final = 0.50m)
        {
            return new Batch
            {
                Id = 123,
                SellerId = 456,
                ItemId = 1,
                QuantityAvailable = 10,
                StartTimeUtc = start,
                EndTimeUtc = end,
                PickupWindowStartUtc = end,
                PickupWindowEndUtc = end.AddHours(1),
                InitialDiscountPercent = initial,
                FinalDiscountPercent = final,
                IncreaseIntervalMinutes = intervalMinutes
            };
        }

        [Fact]
        public void BeforeStart_ReturnsZero()
        {
            var now = DateTime.UtcNow;
            var start = now.AddMinutes(10);
            var end = start.AddHours(2);
            var batch = MakeBatch(start, end);

            var d = batch.GetCurrentDiscountPercent(now);
            Assert.Equal(0m, d);
        }

        [Fact]
        public void AtStart_ReturnsInitial()
        {
            var start = DateTime.UtcNow.AddMinutes(1);
            var end = start.AddHours(2);
            var batch = MakeBatch(start, end);

            var d = batch.GetCurrentDiscountPercent(start);
            Assert.Equal(batch.InitialDiscountPercent, d);
        }

        [Fact]
        public void AfterEnd_ReturnsFinal()
        {
            var start = DateTime.UtcNow.AddMinutes(-10);
            var end = DateTime.UtcNow.AddMinutes(-1);
            var batch = MakeBatch(start, end);

            var d = batch.GetCurrentDiscountPercent(DateTime.UtcNow);
            Assert.Equal(batch.FinalDiscountPercent, d);
        }

        [Fact]
        public void WithinSameInterval_DoesNotChange()
        {
            var start = DateTime.UtcNow;
            var end = start.AddHours(3); // 180 mins
            var batch = MakeBatch(start, end, intervalMinutes: 60);

            // 10 mins and 59 mins -> still 0 completed steps, expect initial
            var d10 = batch.GetCurrentDiscountPercent(start.AddMinutes(10));
            var d59 = batch.GetCurrentDiscountPercent(start.AddMinutes(59));
            Assert.Equal(batch.InitialDiscountPercent, d10);
            Assert.Equal(d10, d59);
        }

        [Fact]
        public void StepsAreMonotonicAndWithinBounds()
        {
            var start = DateTime.UtcNow;
            var end = start.AddHours(4);
            var batch = MakeBatch(start, end, intervalMinutes: 60, initial: 0.10m, final: 0.40m);

            decimal prev = batch.GetCurrentDiscountPercent(start);
            Assert.InRange(prev, batch.InitialDiscountPercent, batch.FinalDiscountPercent);

            // Check each hour boundary up to and including end
            for (int i = 1; i <= 4; i++)
            {
                var t = start.AddMinutes(60 * i);
                var d = batch.GetCurrentDiscountPercent(t);
                Assert.True(d >= prev, $"Discount decreased at step {i}: {d} < {prev}");
                Assert.InRange(d, batch.InitialDiscountPercent, batch.FinalDiscountPercent);
                prev = d;
            }
        }
    }
}
