using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Services
{
    public interface IDiscountService
    {
        decimal GetDiscountPercentForNow(Batch batch, DateTime? nowUtc = null);
        decimal GetDiscountedPrice(decimal basePrice, decimal discountPercent);
    }

    public class DiscountService : IDiscountService
    {
        public decimal GetDiscountPercentForNow(Batch batch, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;
            // Delegate the calculation to Batch so the logic is centralized and deterministic
            return batch.GetCurrentDiscountPercent(now);
        }

        public decimal GetDiscountedPrice(decimal basePrice, decimal discountPercent)
        {
            var clamped = Math.Clamp(discountPercent, 0m, 0.99m);
            return Math.Round(basePrice * (1 - clamped), 2, MidpointRounding.AwayFromZero);
        }
    }
}


