using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services;
using QRCoder;
using System.Globalization;
using System.Text;

namespace MinuteLeftMeals.Controllers
{
    [Authorize(Roles = "Buyer")] 
    public class ReservationController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IDiscountService _discounts;
        public ReservationController(ApplicationDbContext db, IDiscountService discounts)
        {
            _db = db;
            _discounts = discounts;
        }

        // Buyer: current orders (active/pending)
        [HttpGet]
        public async Task<IActionResult> MyOrders(string? q)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var query = _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .Where(r => r.BuyerId == userId && r.Status == ReservationStatus.PendingPickup)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var like = $"%{q.Trim()}%";
                query = query.Where(r => EF.Functions.Like(r.Batch.Item.Name, like) || EF.Functions.Like(r.Batch.Seller.BusinessName, like));
            }

            var list = await query.OrderByDescending(r => r.ReservedAtUtc).ToListAsync();

            return View(list);
        }

        // Buyer: overview with tabs
        [HttpGet]
        public async Task<IActionResult> Orders(string? qActive, string? qPast)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var activeQuery = _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .Where(r => r.BuyerId == userId && r.Status == ReservationStatus.PendingPickup)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(qActive))
            {
                var likeA = $"%{qActive.Trim()}%";
                activeQuery = activeQuery.Where(r => EF.Functions.Like(r.Batch.Item.Name, likeA) || EF.Functions.Like(r.Batch.Seller.BusinessName, likeA));
            }
            var active = await activeQuery.OrderByDescending(r => r.ReservedAtUtc).ToListAsync();

            var pastQuery = _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .Where(r => r.BuyerId == userId && r.Status != ReservationStatus.PendingPickup)
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(qPast))
            {
                var likeP = $"%{qPast.Trim()}%";
                pastQuery = pastQuery.Where(r => EF.Functions.Like(r.Batch.Item.Name, likeP) || EF.Functions.Like(r.Batch.Seller.BusinessName, likeP));
            }
            var past = await pastQuery.OrderByDescending(r => r.ReservedAtUtc).Take(100).ToListAsync();

            var vm = new MinuteLeftMeals.ViewModels.OrdersOverviewViewModel
            {
                Active = active,
                Past = past
            };
            return View(vm);
        }

        // Buyer: order history with optional filters (seller, date range, status)
        [HttpGet]
        public async Task<IActionResult> History(string? seller, DateTime? from, DateTime? to, string? status, int page = 1, int pageSize = 10, string? sort = "date", string? dir = "desc")
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var query = _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .Where(r => r.BuyerId == userId);

            // Status filter: default to non-pending unless an explicit status is provided
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReservationStatus>(status, true, out var parsed))
            {
                query = query.Where(r => r.Status == parsed);
            }
            else
            {
                query = query.Where(r => r.Status != ReservationStatus.PendingPickup);
            }

            if (!string.IsNullOrWhiteSpace(seller))
            {
                query = query.Where(r => EF.Functions.Like(r.Batch.Seller.BusinessName, $"%{seller}%"));
            }

            if (from.HasValue)
            {
                var fromUtc = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Local).ToUniversalTime();
                query = query.Where(r => r.ReservedAtUtc >= fromUtc);
            }

            if (to.HasValue)
            {
                var toUtcExclusive = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
                query = query.Where(r => r.ReservedAtUtc < toUtcExclusive);
            }

            var total = await query.CountAsync();
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            // Sorting
            sort = (sort ?? "date").ToLowerInvariant();
            dir = (dir ?? "desc").ToLowerInvariant() == "asc" ? "asc" : "desc";
            IOrderedQueryable<Reservation> ordered;
            switch (sort)
            {
                case "seller":
                    ordered = dir == "asc"
                        ? query.OrderBy(r => r.Batch.Seller.BusinessName)
                        : query.OrderByDescending(r => r.Batch.Seller.BusinessName);
                    break;
                case "price":
                    ordered = dir == "asc"
                        ? query.OrderBy(r => r.UnitPriceAtReservation)
                        : query.OrderByDescending(r => r.UnitPriceAtReservation);
                    break;
                default: // date
                    ordered = dir == "asc"
                        ? query.OrderBy(r => r.ReservedAtUtc)
                        : query.OrderByDescending(r => r.ReservedAtUtc);
                    break;
            }

            var list = await ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Mark which reservations already have reviews
            var ids = list.Select(r => r.Id).ToList();
            var reviewedIds = await _db.Reviews.Where(rv => ids.Contains(rv.ReservationId)).Select(rv => rv.ReservationId).ToListAsync();
            ViewBag.ReviewedIds = reviewedIds;

            ViewBag.Total = total;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Sort = sort;
            ViewBag.Dir = dir;
            ViewBag.CurrentFilters = new { seller, from = from?.ToString("yyyy-MM-dd"), to = to?.ToString("yyyy-MM-dd"), status };
            return View(list);
        }

        // CSV export for history with same filters
        [HttpGet]
        public async Task<IActionResult> HistoryCsv(string? seller, DateTime? from, DateTime? to, string? status)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var query = _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .Where(r => r.BuyerId == userId);

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReservationStatus>(status, true, out var parsed))
                query = query.Where(r => r.Status == parsed);
            else
                query = query.Where(r => r.Status != ReservationStatus.PendingPickup);

            if (!string.IsNullOrWhiteSpace(seller))
                query = query.Where(r => EF.Functions.Like(r.Batch.Seller.BusinessName, $"%{seller}%"));

            if (from.HasValue)
                query = query.Where(r => r.ReservedAtUtc >= DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Local).ToUniversalTime());
            if (to.HasValue)
                query = query.Where(r => r.ReservedAtUtc < DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime());

            var data = await query.OrderByDescending(r => r.ReservedAtUtc).ToListAsync();
            var sb = new StringBuilder();
            sb.AppendLine("Id,Seller,Item,Quantity,UnitPrice,Status,ReservedAt");
            foreach (var r in data)
            {
                var line = string.Join(',', new[] {
                    r.Id.ToString(),
                    Csv(r.Batch.Seller.BusinessName),
                    Csv(r.Batch.Item.Name),
                    r.Quantity.ToString(CultureInfo.InvariantCulture),
                    r.UnitPriceAtReservation.ToString(CultureInfo.InvariantCulture),
                    r.Status.ToString(),
                    r.ReservedAtUtc.ToLocalTime().ToString("o")
                });
                sb.AppendLine(line);
            }
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "order-history.csv");

            static string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        [HttpPost]
        public async Task<IActionResult> Create(int batchId, int quantity, string? paymentMode)
        {
            var batch = await _db.Batches.Include(b => b.Item).FirstOrDefaultAsync(b => b.Id == batchId);
            if (batch == null) return NotFound();
            if (quantity <= 0) return BadRequest();
            if (batch.QuantityAvailable < quantity) return BadRequest("Insufficient stock");

            var discount = _discounts.GetDiscountPercentForNow(batch);
            var unitPrice = _discounts.GetDiscountedPrice(batch.Item.Price, discount);

            // decrement stock atomically
            batch.QuantityAvailable -= quantity;

            var buyerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            var reservation = new Reservation
            {
                BatchId = batch.Id,
                BuyerId = buyerId,
                Quantity = quantity,
                UnitPriceAtReservation = unitPrice,
                ReservedAtUtc = DateTime.UtcNow,
                QrCodeValue = Guid.NewGuid().ToString(),
                PaymentMode = string.IsNullOrWhiteSpace(paymentMode) ? "Pay at pickup" : paymentMode
            };
            _db.Reservations.Add(reservation);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = reservation.Id });
        }

        public async Task<IActionResult> Details(int id)
        {
            var reservation = await _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .Include(r => r.Buyer)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (reservation == null) return NotFound();
            // Fetch seller phone from ApplicationUser via Seller.UserId
            string? sellerPhone = null;
            if (!string.IsNullOrEmpty(reservation.Batch?.Seller?.UserId))
            {
                var sellerUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == reservation.Batch.Seller.UserId);
                sellerPhone = sellerUser?.PhoneNumber;
            }
            // Fetch existing review if any
            var review = await _db.Reviews.FirstOrDefaultAsync(rv => rv.ReservationId == id);
            ViewBag.Review = review;
            ViewBag.SellerPhone = sellerPhone;
            ViewBag.QrText = reservation.QrCodeValue;
            return View(reservation);
        }

        [AllowAnonymous]
        public IActionResult Qr(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return NotFound();
            using var generator = new QRCodeGenerator();
            var data = generator.CreateQrCode(value, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(data);
            var bytes = qrCode.GetGraphic(10);
            return File(bytes, "image/png");
        }

        [HttpGet]
        public async Task<IActionResult> Status(int id)
        {
            var res = await _db.Reservations
                .Include(r => r.Batch)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (res == null) return NotFound();
            // Authorization: allow buyer who owns it or seller of the batch
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var isBuyer = userId != null && res.BuyerId == userId;
            var sellerIdOfUser = userId == null ? (int?)null : await _db.Sellers.Where(s => s.UserId == userId).Select(s => (int?)s.Id).FirstOrDefaultAsync();
            var isSeller = sellerIdOfUser.HasValue && res.Batch.SellerId == sellerIdOfUser.Value;
            if (!isBuyer && !isSeller)
            {
                return Forbid();
            }
            return Json(new { ready = res.ReadyForPickup, status = res.Status });
        }

        // Bulk status lookup: ids=1,2,3
        [HttpGet]
        public async Task<IActionResult> StatusBulk(string ids)
        {
            if (string.IsNullOrWhiteSpace(ids)) return BadRequest();
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var sellerIdOfUser = userId == null ? (int?)null : await _db.Sellers.Where(s => s.UserId == userId).Select(s => (int?)s.Id).FirstOrDefaultAsync();
            var parsed = ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(s => int.TryParse(s, out var i) ? i : (int?)null)
                            .Where(i => i.HasValue).Select(i => i!.Value).ToList();
            if (parsed.Count == 0) return BadRequest();

            var reses = await _db.Reservations.Include(r => r.Batch)
                .Where(r => parsed.Contains(r.Id))
                .ToListAsync();

            var visible = reses.Where(r => (userId != null && r.BuyerId == userId) || (sellerIdOfUser.HasValue && r.Batch.SellerId == sellerIdOfUser.Value));
            var result = visible.Select(r => new { id = r.Id, ready = r.ReadyForPickup, status = r.Status.ToString() });
            return Json(result);
        }

        // Separate Review page (GET): render review editor without polling
        [HttpGet]
        public async Task<IActionResult> Review(int id)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var res = await _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Item)
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (res == null) return NotFound();
            if (res.BuyerId != userId) return Forbid();
            if (res.Status == ReservationStatus.PendingPickup)
            {
                // Disallow reviewing until completed
                return BadRequest("Reservation not completed yet");
            }

            var existing = await _db.Reviews.FirstOrDefaultAsync(r => r.ReservationId == id);
            ViewBag.Reservation = res;
            // Reuse Review model for editing/creating; default rating 5 for new
            var model = existing ?? new Review { ReservationId = id, Rating = 5 };
            return View("~/Views/Review/Create.cshtml", model);
        }

        // Buyer: submit a review for a completed reservation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(int reservationId, int rating, string? comment)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var res = await _db.Reservations
                .Include(r => r.Batch).ThenInclude(b => b.Seller)
                .FirstOrDefaultAsync(r => r.Id == reservationId);
            if (res == null) return NotFound();
            if (res.BuyerId != userId) return Forbid();
            if (res.Status == ReservationStatus.PendingPickup) return BadRequest("Reservation not completed yet");

            rating = Math.Clamp(rating, 1, 5);

            var existing = await _db.Reviews.FirstOrDefaultAsync(r => r.ReservationId == reservationId);
            if (existing != null)
            {
                existing.Rating = rating;
                existing.Comment = string.IsNullOrWhiteSpace(comment) ? existing.Comment : comment?.Trim();
                existing.CreatedAtUtc = DateTime.UtcNow;
            }
            else
            {
                _db.Reviews.Add(new Review
                {
                    ReservationId = reservationId,
                    Rating = rating,
                    Comment = string.IsNullOrWhiteSpace(comment) ? null : comment!.Trim(),
                    CreatedAtUtc = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = reservationId });
        }
    }
}


