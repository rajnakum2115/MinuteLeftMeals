using System.ComponentModel.DataAnnotations;

namespace MinuteLeftMeals.ViewModels
{
    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    // Buyer profile editing
    public class ProfileViewModel
    {
        [Required]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Phone Number")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be 10 digits, e.g., 1234567890.")]
        public string Phone { get; set; } = string.Empty;
    }

    public class RegisterViewModel
    {
        [Required]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("Password")] 
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Phone Number")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be 10 digits, e.g., 1234567890.")]
        public string Phone { get; set; } = string.Empty;

        // Buyer or Seller (defaulted by controllers when using role-specific flows)
        public string? Role { get; set; } = "Buyer";

        // Optional location
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        // Optional address fields (used by sellers; buyers UI won't expose these)
        public string? AddressLine1 { get; set; }
        public string? AddressLine2 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PostalCode { get; set; }
        public string? Country { get; set; }
    }

    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;
    }

    // Buyer orders overview
    public class OrdersOverviewViewModel
    {
        public List<MinuteLeftMeals.Models.Reservation> Active { get; set; } = new();
        public List<MinuteLeftMeals.Models.Reservation> Past { get; set; } = new();
    }

    public class SellerSummaryVM
    {
        public int SellerId { get; set; }
        public string BusinessName { get; set; } = string.Empty;
        public int ActiveItems { get; set; }
        public int FirstItemId { get; set; }
        public double? DistanceKm { get; set; }
        public string? PhoneNumber { get; set; }
        public double? AvgRating { get; set; }
        public int ReviewCount { get; set; }
    }
}


