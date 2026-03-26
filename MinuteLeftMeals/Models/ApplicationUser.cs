using Microsoft.AspNetCore.Identity;

namespace MinuteLeftMeals.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Profile fields common to buyers and sellers
        public string? DisplayName { get; set; }

        // Location (for geo-filtered listings)
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        // Address fields (used by sellers; buyers will be cleared via SaveLocation)
        public string? AddressLine1 { get; set; }
        public string? AddressLine2 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PostalCode { get; set; }
        public string? Country { get; set; }

        // Convenience flags (authorization is role-based, these are for quick checks/UI)
        public bool IsSeller { get; set; }
    }
}


