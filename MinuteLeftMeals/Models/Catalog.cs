using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MinuteLeftMeals.Models
{
    public class Catalog
    {
        public int Id { get; set; }
        public int SellerId { get; set; }
        [ValidateNever]
        public Seller Seller { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        [ValidateNever]
        public ICollection<Item> Items { get; set; } = new List<Item>();
        [ValidateNever]
        public ICollection<Batch> Batches { get; set; } = new List<Batch>();
    }
}
