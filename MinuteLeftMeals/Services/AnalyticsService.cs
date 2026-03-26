using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services
{
    public interface IAnalyticsService
    {
        Task<SellerAnalyticsSummary> GetSellerSummaryAsync(int sellerId, CancellationToken ct = default);
    }

    public class SellerAnalyticsSummary
    {
        public int ItemsSold { get; set; }
        public int ItemsWasted { get; set; }
        public int ReservationsCount { get; set; }
        public Dictionary<string, int> PopularItems { get; set; } = new();
        public double WasteReductionPercent { get; set; }
    }

    public class AnalyticsService : IAnalyticsService
    {
        private readonly ApplicationDbContext _db;
        public AnalyticsService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<SellerAnalyticsSummary> GetSellerSummaryAsync(int sellerId, CancellationToken ct = default)
        {
            // Basic aggregate metrics; optimized queries can be added later
            var reservations = _db.Reservations.Where(r => r.Batch.SellerId == sellerId);

            var sold = await Task.FromResult(reservations.Where(r => r.Status == ReservationStatus.Completed).Sum(r => r.Quantity));
            var reserved = await Task.FromResult(reservations.Sum(r => r.Quantity));
            var produced = await Task.FromResult(_db.Batches.Where(b => b.SellerId == sellerId).Sum(b => b.QuantityAvailable));
            var wasted = Math.Max(0, produced - sold);

            var popular = await Task.FromResult(
                reservations.GroupBy(r => r.Batch.Item.Name)
                    .OrderByDescending(g => g.Sum(r => r.Quantity))
                    .Take(5)
                    .ToDictionary(g => g.Key, g => g.Sum(r => r.Quantity))
            );

            double wasteReductionPercent = produced == 0 ? 0 : (double)sold / produced * 100.0;

            return new SellerAnalyticsSummary
            {
                ItemsSold = sold,
                ItemsWasted = wasted,
                ReservationsCount = await Task.FromResult(reservations.Count()),
                PopularItems = popular,
                WasteReductionPercent = wasteReductionPercent
            };
        }
    }
}


