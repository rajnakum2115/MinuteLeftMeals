using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MinuteLeftMeals.Models
{
    public class Item
    {
        public int Id { get; set; }
        public int SellerId { get; set; }
        [ValidateNever]
        public Seller Seller { get; set; } = null!;

        public int? CatalogId { get; set; }
        [ValidateNever]
        public Catalog? Catalog { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? Description { get; set; }

        // Optional relative image path under wwwroot (e.g., "/uploads/items/item_123.jpg")
        public string? ImagePath { get; set; }
        
        [ValidateNever]
        public ICollection<Batch> Batches { get; set; } = new List<Batch>();
    }
}


