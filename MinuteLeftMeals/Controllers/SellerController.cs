using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services.Repositories;
using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace MinuteLeftMeals.Controllers
{
    [Authorize(Roles = "Seller")]
    public class SellerController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IReservationRepository _reservations;
        private const string SellerIdSessionKey = "SellerId";

        private int? GetSellerIdFromSession()
        {
            return HttpContext.Session.GetInt32(SellerIdSessionKey);
        }
        private async Task<Seller?> EnsureSellerForCurrentUser()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return null;
            var seller = await _db.Sellers.FirstOrDefaultAsync(s => s.UserId == userId);
            if (seller != null)
            {
                HttpContext.Session.SetInt32(SellerIdSessionKey, seller.Id);
                return seller;
            }
            // Auto-create seller profile if user is in Seller role but profile missing
            if (User.IsInRole("Seller"))
            {
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user != null)
                {
                    seller = new Seller
                    {
                        UserId = user.Id,
                        BusinessName = string.IsNullOrWhiteSpace(user.DisplayName) ? (user.Email ?? user.UserName ?? "Seller") : user.DisplayName,
                        Description = null,
                        Latitude = user.Latitude ?? 0,
                        Longitude = user.Longitude ?? 0
                    };
                    _db.Sellers.Add(seller);
                    await _db.SaveChangesAsync();
                    HttpContext.Session.SetInt32(SellerIdSessionKey, seller.Id);
                    return seller;
                }
            }
            return null;
        }
        public SellerController(ApplicationDbContext db, IReservationRepository reservations)
        {
            _db = db;
            _reservations = reservations;
        }

        // Items
        public async Task<IActionResult> Items(int? catalogId)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var query = _db.Items.Where(i => i.SellerId == seller.Id).AsQueryable();
            ViewBag.CurrentSellerId = seller.Id;
            if (catalogId.HasValue)
            {
                query = query.Where(i => i.CatalogId == catalogId.Value);
                var catalog = await _db.Catalogs.FirstOrDefaultAsync(c => c.Id == catalogId.Value && c.SellerId == seller.Id);
                ViewBag.CatalogFilterId = catalogId.Value;
                ViewBag.CatalogFilterName = catalog?.Name ?? "Catalog";
            }
            var items = await query.ToListAsync();
            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> EditItem(int id)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == id && i.SellerId == seller.Id);
            if (item == null) return NotFound();
            ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditItem(Item model, IFormFile? image, bool deleteImage = false)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == model.Id && i.SellerId == seller.Id);
            if (item == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                return View(model);
            }

            item.Name = model.Name;
            item.Category = model.Category;
            item.Price = model.Price;
            item.Description = model.Description;
            item.CatalogId = model.CatalogId;

            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "items");
            Directory.CreateDirectory(uploadDir);

            if (deleteImage && !string.IsNullOrWhiteSpace(item.ImagePath))
            {
                var oldPhysical = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", item.ImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(oldPhysical)) System.IO.File.Delete(oldPhysical);
                // also delete derivatives
                var baseName = Path.GetFileNameWithoutExtension(oldPhysical);
                var medium = baseName + "_m.jpg";
                var thumb = baseName + "_t.jpg";
                if (System.IO.File.Exists(medium)) System.IO.File.Delete(medium);
                if (System.IO.File.Exists(thumb)) System.IO.File.Delete(thumb);
                item.ImagePath = null;
            }

            if (image != null && image.Length > 0)
            {
                const long MaxBytes = 5L * 1024 * 1024; // 5 MB
                if (image.Length > MaxBytes)
                {
                    ModelState.AddModelError("image", "Image must be 5 MB or smaller.");
                    ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                    return View(model);
                }
                using var ms = new MemoryStream();
                await image.CopyToAsync(ms);
                ms.Position = 0;
                try
                {
                    using var probe = Image.Load(ms.ToArray());
                    if (probe.Width < 100 || probe.Height < 100 || probe.Width > 4000 || probe.Height > 4000)
                    {
                        ModelState.AddModelError("image", "Image dimensions must be between 100x100 and 4000x4000.");
                        ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                        return View(model);
                    }
                }
                catch
                {
                    ModelState.AddModelError("image", "Unsupported or corrupt image file.");
                    ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                    return View(model);
                }

                // delete old
                if (!string.IsNullOrWhiteSpace(item.ImagePath))
                {
                    var oldPhysical = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", item.ImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(oldPhysical)) System.IO.File.Delete(oldPhysical);
                    var baseNameOld = Path.GetFileNameWithoutExtension(oldPhysical);
                    var mediumOld = baseNameOld + "_m.jpg";
                    var thumbOld = baseNameOld + "_t.jpg";
                    if (System.IO.File.Exists(mediumOld)) System.IO.File.Delete(mediumOld);
                    if (System.IO.File.Exists(thumbOld)) System.IO.File.Delete(thumbOld);
                }

                var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext)) ext = ".jpg";
                var fileName = $"item_{item.Id}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);
                await System.IO.File.WriteAllBytesAsync(filePath, ms.ToArray());

                // derivatives
                var mediumPath = Path.Combine(uploadDir, $"item_{item.Id}_m.jpg");
                var thumbPath = Path.Combine(uploadDir, $"item_{item.Id}_t.jpg");
                CreateResizedJpeg(filePath, mediumPath, 800, 800);
                CreateResizedJpeg(filePath, thumbPath, 200, 200);

                item.ImagePath = $"/uploads/items/{fileName}";
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Items));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int id)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == id && i.SellerId == seller.Id);
            if (item == null) return NotFound();
            // Prevent deleting when there are active reservations in its batches
            var active = await _db.Reservations
                .Include(r => r.Batch)
                .CountAsync(r => r.Batch.ItemId == id && r.Status == ReservationStatus.PendingPickup);
            if (active > 0)
            {
                TempData["Error"] = "Cannot delete item with active reservations in its batches.";
                return RedirectToAction(nameof(Items));
            }

            // Remove image files if present
            if (!string.IsNullOrWhiteSpace(item.ImagePath))
            {
                var physical = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", item.ImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(physical)) System.IO.File.Delete(physical);
                var baseName = Path.GetFileNameWithoutExtension(physical);
                var medium = baseName + "_m.jpg";
                var thumb = baseName + "_t.jpg";
                if (System.IO.File.Exists(medium)) System.IO.File.Delete(medium);
                if (System.IO.File.Exists(thumb)) System.IO.File.Delete(thumb);
            }

            _db.Items.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Item deleted.";
            return RedirectToAction(nameof(Items));
        }

        [HttpGet]
        public async Task<IActionResult> CreateItem()
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
            return View(new Item());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateItem(Item item, IFormFile? image)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            if (!ModelState.IsValid)
            {
                ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                return View(item);
            }
            item.SellerId = seller.Id;
            _db.Items.Add(item);
            await _db.SaveChangesAsync();

            // Handle image upload (optional)
            if (image != null && image.Length > 0)
            {
                const long MaxBytes = 5L * 1024 * 1024; // 5 MB
                if (image.Length > MaxBytes)
                {
                    ModelState.AddModelError("image", "Image must be 5 MB or smaller.");
                    ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                    return View(item);
                }
                using var ms = new MemoryStream();
                await image.CopyToAsync(ms);
                ms.Position = 0;
                try
                {
                    using var probe = Image.Load(ms.ToArray());
                    if (probe.Width < 100 || probe.Height < 100 || probe.Width > 4000 || probe.Height > 4000)
                    {
                        ModelState.AddModelError("image", "Image dimensions must be between 100x100 and 4000x4000.");
                        ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                        return View(item);
                    }
                }
                catch
                {
                    ModelState.AddModelError("image", "Unsupported or corrupt image file.");
                    ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                    return View(item);
                }
                // determine extension
                var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext)) ext = ".jpg";

                var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "items");
                Directory.CreateDirectory(uploadDir);
                var fileName = $"item_{item.Id}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);
                await System.IO.File.WriteAllBytesAsync(filePath, ms.ToArray());

                // Generate derivatives
                var mediumPath = Path.Combine(uploadDir, $"item_{item.Id}_m.jpg");
                var thumbPath = Path.Combine(uploadDir, $"item_{item.Id}_t.jpg");
                CreateResizedJpeg(filePath, mediumPath, 800, 800);
                CreateResizedJpeg(filePath, thumbPath, 200, 200);

                item.ImagePath = $"/uploads/items/{fileName}";
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Items));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ItemImage(int id, string? size)
        {
            // removed unused local function TryFile

            var wwwroot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadDir = Path.Combine(wwwroot, "uploads", "items");

            // Derived first if requested
            if (!string.IsNullOrEmpty(size))
            {
                var suffix = size.Equals("t", StringComparison.OrdinalIgnoreCase) || size.Equals("thumb", StringComparison.OrdinalIgnoreCase) ? "_t.jpg" : "_m.jpg";
                var derived = Path.Combine(uploadDir, $"item_{id}{suffix}");
                if (System.IO.File.Exists(derived))
                {
                    var bytes = System.IO.File.ReadAllBytes(derived);
                    Response.Headers["Cache-Control"] = "public, max-age=86400";
                    return File(bytes, "image/jpeg");
                }
            }

            // Prefer DB-stored original
            var item = _db.Items.FirstOrDefault(i => i.Id == id);
            if (item != null && !string.IsNullOrWhiteSpace(item.ImagePath))
            {
                var physical = Path.Combine(wwwroot, item.ImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(physical))
                {
                    var ext = Path.GetExtension(physical).ToLowerInvariant();
                    var contentType = ext == ".png" ? "image/png" : ext == ".gif" ? "image/gif" : "image/jpeg";
                    var bytes = System.IO.File.ReadAllBytes(physical);
                    Response.Headers["Cache-Control"] = "public, max-age=86400";
                    return File(bytes, contentType);
                }
            }
            // Fallback legacy candidates
            var candidates = new[] { $"item_{id}.jpg", $"item_{id}.jpeg", $"item_{id}.png", $"item_{id}.gif" };
            foreach (var name in candidates)
            {
                var p = Path.Combine(uploadDir, name);
                if (System.IO.File.Exists(p))
                {
                    var ext = Path.GetExtension(p).ToLowerInvariant();
                    var contentType = ext == ".png" ? "image/png" : ext == ".gif" ? "image/gif" : "image/jpeg";
                    var bytes = System.IO.File.ReadAllBytes(p);
                    Response.Headers["Cache-Control"] = "public, max-age=86400";
                    return File(bytes, contentType);
                }
            }
            return NotFound();
        }

        // Batches
        public async Task<IActionResult> Batches()
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var batches = await _db.Batches.Include(b => b.Item).Where(b => b.SellerId == seller.Id).ToListAsync();
            return View(batches);
        }

        // Dashboard with KPIs
        public async Task<IActionResult> Dashboard()
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");

            var reservations = await _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Buyer)
                .Where(r => r.Batch.SellerId == seller.Id)
                .ToListAsync();

            var totalOrders = reservations.Count;
            var pendingOrders = reservations.Count(r => r.Status == ReservationStatus.PendingPickup);
            var totalEarningsGross = reservations.Where(r => r.Status == ReservationStatus.Completed)
                .Sum(r => r.UnitPriceAtReservation * r.Quantity);
            var commissionRate = 0.05m;
            var totalCommission = totalEarningsGross * commissionRate;
            var totalEarningsNet = totalEarningsGross - totalCommission;

            ViewBag.TotalOrders = totalOrders;
            ViewBag.PendingOrders = pendingOrders;
            ViewBag.TotalEarnings = totalEarningsNet;
            ViewBag.TotalCommission = totalCommission;

            var latestReviews = await _db.Reviews
                .Include(rv => rv.Reservation).ThenInclude(rs => rs.Batch)
                .Where(rv => rv.Reservation.Batch.SellerId == seller.Id)
                .OrderByDescending(rv => rv.CreatedAtUtc)
                .Take(10)
                .ToListAsync();
            ViewBag.LatestReviews = latestReviews;

            return View();
        }

        // All reviews for this seller
        [HttpGet]
        public async Task<IActionResult> Reviews(int? itemId, int? minRating, DateTime? from, DateTime? to, int page = 1, int pageSize = 10, string sort = "date", string dir = "desc")
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var query = _db.Reviews
                .Include(rv => rv.Reservation).ThenInclude(rs => rs.Buyer)
                .Include(rv => rv.Reservation).ThenInclude(rs => rs.Batch).ThenInclude(b => b.Item)
                .Where(rv => rv.Reservation.Batch.SellerId == seller.Id)
                .AsQueryable();

            // Filters
            if (itemId.HasValue)
                query = query.Where(r => r.Reservation.Batch.ItemId == itemId.Value);
            if (minRating.HasValue)
                query = query.Where(r => r.Rating >= minRating.Value);
            if (from.HasValue)
                query = query.Where(r => r.CreatedAtUtc >= from.Value.ToUniversalTime());
            if (to.HasValue)
                query = query.Where(r => r.CreatedAtUtc <= to.Value.ToUniversalTime());

            // Sorting
            bool asc = string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);
            query = (sort?.ToLower()) switch
            {
                "rating" => asc ? query.OrderBy(r => r.Rating).ThenBy(r => r.CreatedAtUtc) : query.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
                "item" => asc ? query.OrderBy(r => r.Reservation.Batch.Item.Name).ThenBy(r => r.CreatedAtUtc) : query.OrderByDescending(r => r.Reservation.Batch.Item.Name).ThenByDescending(r => r.CreatedAtUtc),
                _ => asc ? query.OrderBy(r => r.CreatedAtUtc) : query.OrderByDescending(r => r.CreatedAtUtc)
            };

            var total = await query.CountAsync();
            var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Min(Math.Max(1, page), pageCount);

            var list = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            var avg = total > 0 ? await query.AverageAsync(r => r.Rating) : 0.0;
            ViewBag.AvgRating = Math.Round(avg, 1, MidpointRounding.AwayFromZero);
            ViewBag.Count = total;

            // For filters UI
            ViewBag.Items = await _db.Items.Where(i => i.SellerId == seller.Id).OrderBy(i => i.Name).ToListAsync();
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Total = total;
            ViewBag.Sort = sort;
            ViewBag.Dir = dir;
            ViewBag.Filters = new { itemId, minRating, from = from?.ToString("yyyy-MM-dd"), to = to?.ToString("yyyy-MM-dd") };

            return View(list);
        }

        // Pending orders list
        public async Task<IActionResult> Orders()
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var pending = await _db.Reservations
                .Include(r => r.Buyer)
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Where(r => r.Batch.SellerId == seller.Id && r.Status == ReservationStatus.PendingPickup)
                .OrderBy(r => r.ReservedAtUtc)
                .ToListAsync();
            return View(pending);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReady(int id)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var ok = await _reservations.MarkReadyAsync(id, seller.Id);
            if (!ok) return NotFound();
            return RedirectToAction(nameof(Orders));
        }

        // Mark ready by scanning a QR URL (GET to allow native camera scanner to open link)
        [HttpGet]
        public async Task<IActionResult> MarkReadyByQr(string qr)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            if (string.IsNullOrWhiteSpace(qr)) return BadRequest();
            var res = await _reservations.GetByQrForSellerAsync(qr, seller.Id);
            if (res == null) return NotFound();
            await _reservations.MarkReadyAsync(res.Id, seller.Id);
            TempData["ReadyMarked"] = true;
            return RedirectToAction(nameof(OrderDetails), new { id = res.Id });
        }

        // QR verification to complete order
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyPickup(string qr)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            if (string.IsNullOrWhiteSpace(qr)) return BadRequest();
            var validation = await _reservations.ValidateForCompletionAsync(qr, seller.Id);
            if (!validation.Found) return NotFound();
            if (!validation.Authorized) return Forbid();
            if (!validation.Ready) return Forbid();
            await _reservations.CompleteByQrAsync(qr, seller.Id);
            // If AJAX request, return JSON
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true });
            }
            TempData["PickupVerified"] = true;
            return RedirectToAction(nameof(Orders));
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var res = await _db.Reservations
                .Include(r => r.Buyer)
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .FirstOrDefaultAsync(r => r.Id == id && r.Batch.SellerId == seller.Id);
            if (res == null) return NotFound();

            var buyerOrderCount = await _db.Reservations.CountAsync(r => r.BuyerId == res.BuyerId && r.Batch.SellerId == seller.Id);
            ViewBag.BuyerOrderCount = buyerOrderCount;

            return View(res);
        }

        [HttpGet]
        public async Task<IActionResult> Catalogs()
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();

            // Compute counts per catalog for display
            var catalogIds = catalogs.Select(c => c.Id).ToList();
            var itemCounts = await _db.Items
                .Where(i => i.SellerId == seller.Id && i.CatalogId != null && catalogIds.Contains(i.CatalogId.Value))
                .GroupBy(i => i.CatalogId!.Value)
                .Select(g => new { CatalogId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CatalogId, x => x.Count);

            var batchCounts = await _db.Batches
                .Where(b => b.SellerId == seller.Id && b.CatalogId.HasValue && catalogIds.Contains(b.CatalogId.Value))
                .GroupBy(b => b.CatalogId!.Value)
                .Select(g => new { CatalogId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CatalogId, x => x.Count);

            ViewBag.ItemCounts = itemCounts;
            ViewBag.BatchCounts = batchCounts;
            return View(catalogs);
        }

        [HttpGet]
        public async Task<IActionResult> CreateCatalog()
        {
            var sid = GetSellerIdFromSession();
            if (!sid.HasValue)
            {
                var seller = await EnsureSellerForCurrentUser();
                if (seller == null) return RedirectToAction("Index", "Home");
                sid = seller.Id;
            }
            return View(new Catalog());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCatalog(Catalog catalog)
        {
            if (!ModelState.IsValid) return View(catalog);
            var sid = GetSellerIdFromSession();
            if (!sid.HasValue)
            {
                var seller = await EnsureSellerForCurrentUser();
                if (seller == null) return RedirectToAction("Index", "Home");
                sid = seller.Id;
            }
            catalog.SellerId = sid.Value;
            _db.Catalogs.Add(catalog);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Catalogs));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCatalog(int id)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var catalog = await _db.Catalogs.FirstOrDefaultAsync(c => c.Id == id && c.SellerId == seller.Id);
            if (catalog == null) return NotFound();
            // FKs on Items/Batches -> CatalogId are configured SetNull; deleting is safe
            _db.Catalogs.Remove(catalog);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Catalog deleted.";
            return RedirectToAction(nameof(Catalogs));
        }

        [HttpGet]
        public async Task<IActionResult> EditCatalog(int id)
        {
            var sid = GetSellerIdFromSession();
            if (!sid.HasValue)
            {
                var seller = await EnsureSellerForCurrentUser();
                if (seller == null) return RedirectToAction("Index", "Home");
                sid = seller.Id;
            }
            var catalog = await _db.Catalogs.FirstOrDefaultAsync(c => c.Id == id && c.SellerId == sid.Value);
            if (catalog == null) return NotFound();
            return View(catalog);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCatalog(Catalog model)
        {
            if (!ModelState.IsValid) return View(model);
            var sid = GetSellerIdFromSession();
            if (!sid.HasValue)
            {
                var seller = await EnsureSellerForCurrentUser();
                if (seller == null) return RedirectToAction("Index", "Home");
                sid = seller.Id;
            }
            var catalog = await _db.Catalogs.FirstOrDefaultAsync(c => c.Id == model.Id && c.SellerId == sid.Value);
            if (catalog == null) return NotFound();
            catalog.Name = model.Name;
            catalog.Description = model.Description;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Catalogs));
        }
        public async Task<IActionResult> CreateBatch()
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            ViewBag.Items = await _db.Items.Where(i => i.SellerId == seller.Id).ToListAsync();
            ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
            return View(new Batch());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBatch(Batch batch)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");

            // Server-side validation
            if (batch.QuantityAvailable <= 0)
            {
                ModelState.AddModelError(nameof(Batch.QuantityAvailable), "Quantity must be greater than 0.");
            }
            if (batch.StartTimeUtc >= batch.EndTimeUtc)
            {
                ModelState.AddModelError(nameof(Batch.StartTimeUtc), "Start time must be before End time.");
                ModelState.AddModelError(nameof(Batch.EndTimeUtc), "End time must be after Start time.");
            }
            if (batch.PickupWindowStartUtc >= batch.PickupWindowEndUtc)
            {
                ModelState.AddModelError(nameof(Batch.PickupWindowStartUtc), "Pickup start must be before pickup end.");
                ModelState.AddModelError(nameof(Batch.PickupWindowEndUtc), "Pickup end must be after pickup start.");
            }
            if (batch.InitialDiscountPercent < 0m || batch.InitialDiscountPercent > 0.99m)
            {
                ModelState.AddModelError(nameof(Batch.InitialDiscountPercent), "Initial discount must be between 0.00 and 0.99.");
            }
            if (batch.FinalDiscountPercent < 0m || batch.FinalDiscountPercent > 0.99m)
            {
                ModelState.AddModelError(nameof(Batch.FinalDiscountPercent), "Final discount must be between 0.00 and 0.99.");
            }
            if (batch.InitialDiscountPercent > batch.FinalDiscountPercent)
            {
                ModelState.AddModelError(nameof(Batch.FinalDiscountPercent), "Final discount must be greater than or equal to Initial discount.");
            }
            if (batch.IncreaseIntervalMinutes <= 0)
            {
                ModelState.AddModelError(nameof(Batch.IncreaseIntervalMinutes), "Increase interval must be a positive number of minutes.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Items = await _db.Items.Where(i => i.SellerId == seller.Id).ToListAsync();
                ViewBag.Catalogs = await _db.Catalogs.Where(c => c.SellerId == seller.Id).ToListAsync();
                return View(batch);
            }
            batch.SellerId = seller.Id;
            _db.Batches.Add(batch);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Batches));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBatch(int id)
        {
            var seller = await EnsureSellerForCurrentUser();
            if (seller == null) return RedirectToAction("Index", "Home");
            var batch = await _db.Batches.FirstOrDefaultAsync(b => b.Id == id && b.SellerId == seller.Id);
            if (batch == null) return NotFound();
            // Block delete if there are active reservations
            var active = await _db.Reservations.CountAsync(r => r.BatchId == id && r.Status == ReservationStatus.PendingPickup);
            if (active > 0)
            {
                TempData["Error"] = "Cannot delete batch with active reservations.";
                return RedirectToAction(nameof(Batches));
            }
            _db.Batches.Remove(batch);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Batch deleted.";
            return RedirectToAction(nameof(Batches));
        }
        private static void CreateResizedJpeg(string srcPath, string destPath, int maxWidth, int maxHeight)
        {
            using var image = Image.Load(srcPath);
            var options = new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new SixLabors.ImageSharp.Size(maxWidth, maxHeight)
            };
            image.Mutate(x => x.Resize(options));
            var encoder = new JpegEncoder { Quality = 85 };
            image.Save(destPath, encoder);
        }
    }
}


