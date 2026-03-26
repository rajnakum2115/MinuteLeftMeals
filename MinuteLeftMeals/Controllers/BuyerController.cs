using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Services;
using MinuteLeftMeals.Services.Repositories;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Controllers
{
    [Authorize(Roles = "Buyer,Seller")] // allow browsing for both, restrict reservations elsewhere
    public class BuyerController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IGeoFilterService _geo;
        private readonly IBatchRepository _batches;
        private readonly IConfiguration _config;

        public BuyerController(ApplicationDbContext db, IGeoFilterService geo, IConfiguration config, IBatchRepository batches)
        {
            _db = db;
            _geo = geo;
            _config = config;
            _batches = batches;
        }      
        // Sellers home: show one card per restaurant (seller) that currently has active items
        [AllowAnonymous]
        public async Task<IActionResult> Sellers(double? lat, double? lon, double distanceKm = 5, string? q = null, string sort = "name")
        {
            var now = DateTime.UtcNow;
            var active = await _batches.GetActiveBatchesWithItemSellerAsync(now);

            // If no coordinates provided, try to use stored user coordinates to always show distance
            if (!lat.HasValue || !lon.HasValue)
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
                    if (user?.Latitude != null && user.Longitude != null)
                    {
                        lat = user.Latitude; lon = user.Longitude;
                    }
                }
            }

            if (lat.HasValue && lon.HasValue)
            {
                active = active.Where(b => _geo.IsWithinDistance(lat.Value, lon.Value, b.Seller.Latitude, b.Seller.Longitude, distanceKm)).ToList();
            }

            // Precompute ratings per seller
            var ratings = await _db.Reviews
                .Include(r => r.Reservation).ThenInclude(res => res.Batch)
                .GroupBy(r => r.Reservation.Batch.SellerId)
                .Select(g => new { SellerId = g.Key, Avg = g.Average(x => x.Rating), Count = g.Count() })
                .ToDictionaryAsync(x => x.SellerId, x => new { x.Avg, x.Count });

            var groups = active
                .GroupBy(b => b.Seller)
                .Select(g => new ViewModels.SellerSummaryVM
                {
                    SellerId = g.Key.Id,
                    BusinessName = g.Key.BusinessName,
                    ActiveItems = g.Count(),
                    FirstItemId = g.Select(x => x.Item.Id).FirstOrDefault(),
                    DistanceKm = (lat.HasValue && lon.HasValue) ? _geo.CalculateDistanceKm(lat.Value, lon.Value, g.Key.Latitude, g.Key.Longitude) : (double?)null,
                    PhoneNumber = g.Key.PhoneNumber,
                    AvgRating = ratings.ContainsKey(g.Key.Id) ? Math.Round(ratings[g.Key.Id].Avg, 1, MidpointRounding.AwayFromZero) : (double?)null,
                    ReviewCount = ratings.ContainsKey(g.Key.Id) ? ratings[g.Key.Id].Count : 0
                })
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var ql = q.Trim().ToLowerInvariant();
                groups = groups.Where(s => s.BusinessName.ToLower().Contains(ql)).AsQueryable();
            }

            List<ViewModels.SellerSummaryVM> list;
            switch ((sort ?? "name").ToLowerInvariant())
            {
                case "distance":
                    list = groups.OrderBy(s => s.DistanceKm ?? double.MaxValue).ThenBy(s => s.BusinessName).ToList();
                    break;
                case "items":
                    list = groups.OrderByDescending(s => s.ActiveItems).ThenBy(s => s.BusinessName).ToList();
                    break;
                default:
                    list = groups.OrderBy(s => s.BusinessName).ToList();
                    break;
            }

            ViewBag.Q = q;
            ViewBag.Sort = sort;
            ViewBag.Lat = lat; ViewBag.Lon = lon; ViewBag.DistanceKm = distanceKm;
            return View(list);
        }

        // Items for a given seller (only active batches)
        [AllowAnonymous]
        public async Task<IActionResult> SellerItems(int id, int? catalogId)
        {
            var now = DateTime.UtcNow;
            var seller = await _db.Sellers.FirstOrDefaultAsync(s => s.Id == id);
            if (seller == null) return NotFound();
            var batches = (await _batches.GetActiveBatchesWithItemSellerAsync(now))
                .Where(b => b.SellerId == id)
                .ToList();

            // Catalogs for this seller
            var catalogs = await _db.Catalogs.Where(c => c.SellerId == id).OrderBy(c => c.Name).ToListAsync();
            var catalogNames = catalogs.ToDictionary(c => c.Id, c => c.Name);
            ViewBag.Catalogs = catalogs;
            ViewBag.SelectedCatalogId = catalogId;

            // Order: selected catalog first (if any), then others; within group, by item name
            if (catalogId.HasValue)
            {
                batches = batches
                    .OrderBy(b => b.CatalogId == catalogId.Value || (b.CatalogId == null && b.Item.CatalogId == catalogId.Value) ? 0 : 1)
                    .ThenBy(b => b.CatalogId.HasValue ? (catalogNames.ContainsKey(b.CatalogId.Value) ? catalogNames[b.CatalogId.Value] : "Uncategorized") : (b.Item.CatalogId.HasValue && catalogNames.ContainsKey(b.Item.CatalogId.Value) ? catalogNames[b.Item.CatalogId.Value] : "Uncategorized"))
                    .ThenBy(b => b.Item.Name)
                    .ToList();
            }
            else
            {
                batches = batches
                    .OrderBy(b => b.CatalogId.HasValue ? (catalogNames.ContainsKey(b.CatalogId.Value) ? catalogNames[b.CatalogId.Value] : "Uncategorized") : (b.Item.CatalogId.HasValue && catalogNames.ContainsKey(b.Item.CatalogId.Value) ? catalogNames[b.Item.CatalogId.Value] : "Uncategorized"))
                    .ThenBy(b => b.Item.Name)
                    .ToList();
            }

            ViewBag.CatalogNames = catalogNames;
            // Ratings for this seller
            var ratingData = await _db.Reviews
                .Include(r => r.Reservation).ThenInclude(res => res.Batch)
                .Where(r => r.Reservation.Batch.SellerId == id)
                .GroupBy(r => r.Reservation.Batch.SellerId)
                .Select(g => new { Avg = g.Average(x => x.Rating), Count = g.Count() })
                .FirstOrDefaultAsync();
            ViewBag.AvgRating = ratingData?.Avg;
            ViewBag.ReviewCount = ratingData?.Count ?? 0;
            ViewBag.Seller = seller;
            return View(batches);
        }

        [Authorize(Roles = "Buyer")]
        [HttpGet]
        public async Task<IActionResult> Location()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return Unauthorized();
            var vm = new MinuteLeftMeals.ViewModels.RegisterViewModel
            {
                DisplayName = user.DisplayName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Latitude = user.Latitude,
                Longitude = user.Longitude,
                Role = "Buyer"
            };
            return View(vm);
        }

        [Authorize(Roles = "Buyer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateLocation(MinuteLeftMeals.ViewModels.RegisterViewModel model)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return Unauthorized();

            user.Latitude = model.Latitude;
            user.Longitude = model.Longitude;

            await _db.SaveChangesAsync();
            TempData["LocationSaved"] = true;
            return RedirectToAction(nameof(Location));
        }

        [Authorize(Roles = "Buyer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveLocation([FromForm] double lat, [FromForm] double lon)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return Unauthorized();
            // If no change (up to 6 decimal places), do nothing
            double round(double v) => Math.Round(v, 6, MidpointRounding.AwayFromZero);
            var newLat = round(lat);
            var newLon = round(lon);
            var curLat = user.Latitude.HasValue ? round(user.Latitude.Value) : (double?)null;
            var curLon = user.Longitude.HasValue ? round(user.Longitude.Value) : (double?)null;
            if (curLat.HasValue && curLon.HasValue && curLat.Value == newLat && curLon.Value == newLon)
            {
                return Ok(); // unchanged
            }
            // Update user location and clear address fields (we no longer store manual address)
            user.Latitude = newLat;
            user.Longitude = newLon;
            user.AddressLine1 = null;
            user.AddressLine2 = null;
            user.City = null;
            user.State = null;
            user.PostalCode = null;
            user.Country = null;

            // Sync buyer snapshot if exists
            var buyer = await _db.Buyers.FirstOrDefaultAsync(b => b.UserId == userId);
            if (buyer != null)
            {
                buyer.Latitude = newLat;
                buyer.Longitude = newLon;
            }

            await _db.SaveChangesAsync();
            return Ok();
        }
    }
}


