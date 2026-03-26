using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MinuteLeftMeals.Models
{
    public class Batch
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        [ValidateNever]
        public Item Item { get; set; } = null!;
        public int SellerId { get; set; }
        [ValidateNever]
        public Seller Seller { get; set; } = null!;

        public int? CatalogId { get; set; }
        [ValidateNever]
        public Catalog? Catalog { get; set; }

        public int QuantityAvailable { get; set; }

        public DateTime StartTimeUtc { get; set; }
        public DateTime EndTimeUtc { get; set; }

        public DateTime PickupWindowStartUtc { get; set; }
        public DateTime PickupWindowEndUtc { get; set; }

        // Discount decay parameters (simple linear decay for MVP)
        public decimal InitialDiscountPercent { get; set; } // e.g., 0.10 = 10%
        public decimal FinalDiscountPercent { get; set; } // e.g., 0.50 = 50%

        // Interval (in minutes) at which the discount should step up randomly.
        // Example: 120 means discount increases every 2 hours.
        public int IncreaseIntervalMinutes { get; set; } = 60;

        /// <summary>
        /// Computes the current discount percent at the given time using a deterministic
        /// random stepwise increase between <see cref="StartTimeUtc"/> and <see cref="EndTimeUtc"/>.
        ///
        /// Behavior:
        /// - Before StartTimeUtc: returns 0 (no discount).
        /// - At StartTimeUtc: returns InitialDiscountPercent.
        /// - In-between: increases at every IncreaseIntervalMinutes using a seeded RNG so results are stable.
        /// - At/After EndTimeUtc: returns FinalDiscountPercent.
        ///
        /// The random steps are generated as positive weights that sum to 1, then scaled to the
        /// total discount delta so increases are monotonic and capped at FinalDiscountPercent.
        /// </summary>
        public decimal GetCurrentDiscountPercent(DateTime nowUtc)
        {
            // Validate time window
            if (EndTimeUtc <= StartTimeUtc)
            {
                // Degenerate window: fall back to final if times are invalid or identical
                return FinalDiscountPercent;
            }

            if (nowUtc < StartTimeUtc)
            {
                return 0m;
            }

            if (nowUtc >= EndTimeUtc)
            {
                return FinalDiscountPercent;
            }

            // Guard interval
            var intervalMinutes = IncreaseIntervalMinutes > 0 ? IncreaseIntervalMinutes : 60;

            var totalMinutes = (EndTimeUtc - StartTimeUtc).TotalMinutes;
            var totalSteps = Math.Max(1, (int)Math.Ceiling(totalMinutes / intervalMinutes));

            var elapsedMinutes = (nowUtc - StartTimeUtc).TotalMinutes;
            var elapsedSteps = (int)Math.Floor(elapsedMinutes / intervalMinutes);
            elapsedSteps = Math.Clamp(elapsedSteps, 0, totalSteps); // number of completed steps

            // If at exact start with 0 completed steps, return the initial discount
            if (elapsedSteps <= 0)
            {
                return InitialDiscountPercent;
            }

            // Deterministic random weights using a fixed seed
            // Seed includes Id and SellerId so different batches/sellers have different patterns
            int seed = HashSeed(Id, SellerId, totalSteps);
            var rand = new Random(seed);

            // Generate positive weights via -ln(U) (Exponential(1)) and normalize (Dirichlet-like)
            var weights = new double[totalSteps];
            double sum = 0d;
            for (int i = 0; i < totalSteps; i++)
            {
                // Ensure U in (0,1)
                double u = Math.Max(double.Epsilon, 1.0 - rand.NextDouble());
                double w = -Math.Log(u);
                weights[i] = w;
                sum += w;
            }

            // Prefix sum up to the elapsed steps
            double prefix = 0d;
            for (int i = 0; i < Math.Min(elapsedSteps, totalSteps); i++)
            {
                prefix += weights[i];
            }

            double proportion = sum > 0 ? Math.Min(1d, Math.Max(0d, prefix / sum)) : 0d;
            decimal delta = FinalDiscountPercent - InitialDiscountPercent;
            decimal current = InitialDiscountPercent + (decimal)proportion * delta;

            // Clamp to [Initial, Final]
            if (delta >= 0)
            {
                current = Math.Min(FinalDiscountPercent, Math.Max(InitialDiscountPercent, current));
            }
            else
            {
                // In case someone configures a decreasing schedule (shouldn't for this feature)
                current = Math.Max(FinalDiscountPercent, Math.Min(InitialDiscountPercent, current));
            }

            return current;
        }

        private static int HashSeed(int id, int sellerId, int totalSteps)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + id;
                hash = hash * 31 + sellerId;
                hash = hash * 31 + totalSteps;
                return hash;
            }
        }
    }
}


