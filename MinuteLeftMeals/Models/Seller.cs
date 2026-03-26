using System.ComponentModel.DataAnnotations;

namespace MinuteLeftMeals.Models
{
    public class Seller
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty; // FK to ApplicationUser

        public string BusinessName { get; set; } = string.Empty;
        public string? Description { get; set; }

        // Public contact phone for the business (snapshot from ApplicationUser at creation)
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be 10 digits, e.g., 1234567890.")]
        public string? PhoneNumber { get; set; }

        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public ICollection<Item> Items { get; set; } = new List<Item>();
        public ICollection<Batch> Batches { get; set; } = new List<Batch>();
        public ICollection<Catalog> Catalogs { get; set; } = new List<Catalog>();
    }
}


