namespace MinuteLeftMeals.Models
{
    public class Reservation
    {
        public int Id { get; set; }
        public int BatchId { get; set; }
        public Batch Batch { get; set; } = null!;

        public string BuyerId { get; set; } = string.Empty; // FK to ApplicationUser
        public ApplicationUser Buyer { get; set; } = null!;

        public int Quantity { get; set; }
        public decimal UnitPriceAtReservation { get; set; }
        public DateTime ReservedAtUtc { get; set; }

        public string QrCodeValue { get; set; } = string.Empty;

        // Payment mode (e.g., "Pay at pickup", "Online")
        public string PaymentMode { get; set; } = "Pay at pickup";

        public ReservationStatus Status { get; set; } = ReservationStatus.PendingPickup;

        // Seller can mark it ready before buyer arrives
        public bool ReadyForPickup { get; set; }
        public DateTime? ReadyMarkedAtUtc { get; set; }

        // Razorpay fields (nullable; only set for online payments)
        public string? RazorpayOrderId { get; set; }
        public string? RazorpayPaymentId { get; set; }
        public string? RazorpaySignature { get; set; }

        // Payment accounting
        public decimal AmountPaid { get; set; } // 0 for Pay at pickup until collected offline
        public string? Currency { get; set; }

        // Payer details (only for supported methods like UPI)
        public string? PayerUpi { get; set; }
    }

    public enum ReservationStatus
    {
        PendingPickup = 0,
        Completed = 1,
        Expired = 2
    }
}


