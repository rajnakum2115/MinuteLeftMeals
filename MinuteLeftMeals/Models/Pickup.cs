namespace MinuteLeftMeals.Models
{
    public class Pickup
    {
        public int Id { get; set; }
        public int ReservationId { get; set; }
        public Reservation Reservation { get; set; } = null!;

        public DateTime? PickedUpAtUtc { get; set; }
        public bool VerifiedBySeller { get; set; }
        public bool FailedPickup { get; set; }
    }
}


