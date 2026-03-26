using System.ComponentModel.DataAnnotations;

namespace MinuteLeftMeals.Models
{
    public class Buyer
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty; // FK to ApplicationUser.Id

        [Required]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits (e.g., 1234567890).")]
        public string PhoneNumber { get; set; } = string.Empty;

        // Optional: store buyer location snapshot
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        // Snapshot of identity info (do NOT store password)
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
    }
}
