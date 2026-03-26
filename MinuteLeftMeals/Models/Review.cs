namespace MinuteLeftMeals.Models
{
    public class Review
    {
        public int Id { get; set; }
        public int ReservationId { get; set; }
        public Reservation Reservation { get; set; } = null!;

        public int Rating { get; set; } // 1-5
        public string? Comment { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}


