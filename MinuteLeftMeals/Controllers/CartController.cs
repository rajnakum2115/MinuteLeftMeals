using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

namespace MinuteLeftMeals.Controllers
{
    [Authorize(Roles = "Buyer")] 
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IDiscountService _discounts;
        private readonly IConfiguration _config;
        public CartController(ApplicationDbContext db, IDiscountService discounts, IConfiguration config)
        {
            _db = db; _discounts = discounts; _config = config;
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Add(int batchId, int quantity = 1)
        {
            if (quantity <= 0) quantity = 1;
            var batch = await _db.Batches.Include(b => b.Item).Include(b => b.Seller).FirstOrDefaultAsync(b => b.Id == batchId);
            if (batch == null) return NotFound();
            if (batch.QuantityAvailable < 1) return BadRequest("Out of stock");

            var cart = HttpContext.Session.GetCart();
            var existing = cart.Items.FirstOrDefault(i => i.BatchId == batchId);
            if (existing == null)
                cart.Items.Add(new CartItemSession { BatchId = batchId, Quantity = Math.Min(quantity, batch.QuantityAvailable) });
            else
                existing.Quantity = Math.Min(existing.Quantity + quantity, batch.QuantityAvailable);
            HttpContext.Session.SetCart(cart);

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var cart = HttpContext.Session.GetCart();
            var ids = cart.Items.Select(i => i.BatchId).ToList();
            var batches = await _db.Batches
                .Include(b => b.Item).Include(b => b.Seller)
                .Where(b => ids.Contains(b.Id)).ToListAsync();

            var vm = BuildViewModel(cart, batches);
            return View(vm);
        }

        [HttpPost]
        public IActionResult Update(int batchId, int quantity)
        {
            var cart = HttpContext.Session.GetCart();
            var item = cart.Items.FirstOrDefault(i => i.BatchId == batchId);
            if (item != null)
            {
                item.Quantity = Math.Max(1, quantity);
                HttpContext.Session.SetCart(cart);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Remove(int batchId)
        {
            var cart = HttpContext.Session.GetCart();
            cart.Items.RemoveAll(i => i.BatchId == batchId);
            HttpContext.Session.SetCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult ApplyPromo(string code)
        {
            var cart = HttpContext.Session.GetCart();
            var dict = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            {
                {"SAVE5", 0.05m}, {"SAVE10", 0.10m}, {"WELCOME", 0.07m}
            };
            if (!string.IsNullOrWhiteSpace(code) && dict.TryGetValue(code.Trim(), out var pct))
            {
                cart.PromoCode = code.Trim(); cart.PromoPercent = pct;
            }
            else
            {
                cart.PromoCode = null; cart.PromoPercent = 0m;
            }
            HttpContext.Session.SetCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult SetPayment(string paymentMode)
        {
            var cart = HttpContext.Session.GetCart();
            if (!string.IsNullOrWhiteSpace(paymentMode))
                cart.PaymentMode = paymentMode;
            HttpContext.Session.SetCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> PayNow()
        {
            var cart = HttpContext.Session.GetCart();
            if (cart.Items.Count == 0) return RedirectToAction(nameof(Index));

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return Unauthorized();
            if (string.IsNullOrWhiteSpace(cart.PaymentMode))
            {
                TempData["CartError"] = "Please select a payment method before paying.";
                return RedirectToAction(nameof(Index));
            }

            // Re-load batches and validate stock
            var ids = cart.Items.Select(i => i.BatchId).ToList();
            var batches = await _db.Batches.Include(b => b.Item).Where(b => ids.Contains(b.Id)).ToListAsync();
            foreach (var ci in cart.Items)
            {
                var b = batches.FirstOrDefault(x => x.Id == ci.BatchId);
                if (b == null) return NotFound();
                if (b.QuantityAvailable < ci.Quantity)
                {
                    TempData["CartError"] = $"Insufficient stock for {b.Item.Name}.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // If online payment is selected, client must go through Razorpay flow
            if ((cart.PaymentMode ?? string.Empty).Equals("Online", StringComparison.OrdinalIgnoreCase))
            {
                // Redirect back; frontend JS will handle Razorpay checkout via CreateRazorpayOrder
                return RedirectToAction(nameof(Index));
            }

            // Create reservations per item (Pay at pickup)
            foreach (var ci in cart.Items)
            {
                var b = batches.First(x => x.Id == ci.BatchId);
                var discount = _discounts.GetDiscountPercentForNow(b);
                var unitPrice = _discounts.GetDiscountedPrice(b.Item.Price, discount);
                b.QuantityAvailable -= ci.Quantity;
                var reservation = new Reservation
                {
                    BatchId = b.Id,
                    BuyerId = userId,
                    Quantity = ci.Quantity,
                    UnitPriceAtReservation = unitPrice,
                    ReservedAtUtc = DateTime.UtcNow,
                    QrCodeValue = Guid.NewGuid().ToString(),
                    PaymentMode = cart.PaymentMode ?? "Pay at pickup",
                    AmountPaid = 0m,
                    Currency = null
                };
                _db.Reservations.Add(reservation);
            }
            await _db.SaveChangesAsync();
            HttpContext.Session.ClearCart();
            TempData["CartPaid"] = true;
            return RedirectToAction("MyOrders", "Reservation");
        }

        [HttpPost]
        public IActionResult CreateRazorpayOrder()
        {
            var cart = HttpContext.Session.GetCart();
            if (!string.Equals(cart.PaymentMode, "Online", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Payment mode is not Online.");

            // Calculate payable amount in paise
            var ids = cart.Items.Select(i => i.BatchId).ToList();
            var batches = _db.Batches
                .Include(b => b.Item)
                .Include(b => b.Seller)
                .Where(b => ids.Contains(b.Id)).ToList();
            var vm = BuildViewModel(cart, batches);
            var amountPaise = (int)Math.Round(vm.Total * 100m, MidpointRounding.AwayFromZero);

            var enabled = _config.GetValue<bool>("Razorpay:Enabled");
            var keyId = (_config["Razorpay:KeyId"] ?? string.Empty).Trim();
            var keySecret = (_config["Razorpay:KeySecret"] ?? string.Empty).Trim();
            var currency = _config["Razorpay:Currency"] ?? "INR";
            if (!enabled || string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
                return BadRequest("Razorpay not configured.");

            // Use minimal dependency on SDK; create order via REST using SDK types if available
            try
            {
                var client = new Razorpay.Api.RazorpayClient(keyId, keySecret);
                var options = new Dictionary<string, object>
                {
                    {"amount", amountPaise},
                    {"currency", currency},
                    {"receipt", Guid.NewGuid().ToString()},
                    {"payment_capture", 1}
                };
                var order = client.Order.Create(options);

                return Json(new
                {
                    key = keyId,
                    amount = amountPaise,
                    currency,
                    order_id = order["id"].ToString(),
                    buyer_name = User.Identity?.Name ?? "Buyer"
                });
            }
            catch (Razorpay.Api.Errors.BadRequestError bre)
            {
                var keyHint = string.IsNullOrEmpty(keyId) ? "" : (" (keyId=" + (keyId.Length > 8 ? keyId.Substring(0, 8) + "…" : keyId) + ")");
                return BadRequest("Razorpay auth or request error: " + bre.Message + keyHint);
            }
            catch (Exception ex)
            {
                return BadRequest("Razorpay error: " + ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> VerifyRazorpay([FromForm] string razorpay_payment_id, [FromForm] string razorpay_order_id, [FromForm] string razorpay_signature)
        {
            var cart = HttpContext.Session.GetCart();
            if (!string.Equals(cart.PaymentMode, "Online", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Payment mode is not Online.");

            var keySecret = _config["Razorpay:KeySecret"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(keySecret)) return BadRequest("Razorpay not configured.");

            // Verify signature: HMAC_SHA256(order_id|payment_id)
            var payload = $"{razorpay_order_id}|{razorpay_payment_id}";
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(keySecret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var expected = BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
            if (!string.Equals(expected, razorpay_signature, StringComparison.OrdinalIgnoreCase))
                return BadRequest("Invalid payment signature.");

            // Optional: fetch payment details to capture UPI VPA and currency
            string? payerUpi = null;
            string? payCurrency = null;
            try
            {
                var keyId = _config["Razorpay:KeyId"] ?? string.Empty;
                var client = new Razorpay.Api.RazorpayClient(keyId, keySecret);
                var payment = client.Payment.Fetch(razorpay_payment_id);
                if (payment != null)
                {
                    payCurrency = payment["currency"]?.ToString();
                    var method = payment["method"]?.ToString();
                    if (string.Equals(method, "upi", StringComparison.OrdinalIgnoreCase))
                    {
                        payerUpi = payment["vpa"]?.ToString();
                    }
                }
            }
            catch { /* non-fatal; continue */ }

            // Proceed to create reservations and clear cart
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return Unauthorized();

            var ids = cart.Items.Select(i => i.BatchId).ToList();
            var batches = await _db.Batches.Include(b => b.Item).Where(b => ids.Contains(b.Id)).ToListAsync();

            // Compute totals to apportion commission and promo across lines
            decimal productSubtotal = 0m;
            var lineSubtotals = new Dictionary<int, decimal>();
            foreach (var ci in cart.Items)
            {
                var b0 = batches.First(x => x.Id == ci.BatchId);
                var disc0 = _discounts.GetDiscountPercentForNow(b0);
                var unit0 = _discounts.GetDiscountedPrice(b0.Item.Price, disc0);
                var sub0 = unit0 * ci.Quantity;
                lineSubtotals[ci.BatchId] = sub0;
                productSubtotal += sub0;
            }
            var commission = Math.Round(productSubtotal * 0.05m, 2, MidpointRounding.AwayFromZero);
            var promoDiscount = Math.Round(productSubtotal * cart.PromoPercent, 2, MidpointRounding.AwayFromZero);
            var currency = _config["Razorpay:Currency"] ?? "INR";

            foreach (var ci in cart.Items)
            {
                var b = batches.First(x => x.Id == ci.BatchId);
                var discount = _discounts.GetDiscountPercentForNow(b);
                var unitPrice = _discounts.GetDiscountedPrice(b.Item.Price, discount);
                b.QuantityAvailable -= ci.Quantity;
                var lineSub = lineSubtotals[ci.BatchId];
                var ratio = productSubtotal > 0 ? (lineSub / productSubtotal) : 0m;
                var commissionShare = Math.Round(commission * ratio, 2, MidpointRounding.AwayFromZero);
                var promoShare = Math.Round(promoDiscount * ratio, 2, MidpointRounding.AwayFromZero);
                var amountPaid = lineSub + commissionShare - promoShare;
                var reservation = new Reservation
                {
                    BatchId = b.Id,
                    BuyerId = userId,
                    Quantity = ci.Quantity,
                    UnitPriceAtReservation = unitPrice,
                    ReservedAtUtc = DateTime.UtcNow,
                    QrCodeValue = Guid.NewGuid().ToString(),
                    PaymentMode = "Online",
                    RazorpayOrderId = razorpay_order_id,
                    RazorpayPaymentId = razorpay_payment_id,
                    RazorpaySignature = razorpay_signature,
                    AmountPaid = amountPaid,
                    Currency = currency,
                    PayerUpi = payerUpi
                };
                _db.Reservations.Add(reservation);
            }
            await _db.SaveChangesAsync();
            HttpContext.Session.ClearCart();

            return Json(new { ok = true, redirect = Url.Action("MyOrders", "Reservation") });
        }

        private CartViewModel BuildViewModel(CartSession cart, List<Batch> batches)
        {
            var lines = new List<CartLineVM>();
            decimal productSubtotal = 0m;
            foreach (var ci in cart.Items)
            {
                var b = batches.FirstOrDefault(x => x.Id == ci.BatchId);
                if (b == null) continue;
                var discount = _discounts.GetDiscountPercentForNow(b);
                var unit = _discounts.GetDiscountedPrice(b.Item.Price, discount);
                var subtotal = unit * ci.Quantity;
                productSubtotal += subtotal;
                lines.Add(new CartLineVM
                {
                    BatchId = b.Id,
                    ItemName = b.Item.Name,
                    SellerName = b.Seller?.BusinessName ?? string.Empty,
                    Quantity = ci.Quantity,
                    UnitPrice = unit,
                    DiscountPercent = discount,
                    Subtotal = subtotal
                });
            }
            var commission = Math.Round(productSubtotal * 0.05m, 2, MidpointRounding.AwayFromZero);
            var promoDiscount = Math.Round(productSubtotal * cart.PromoPercent, 2, MidpointRounding.AwayFromZero);
            var total = productSubtotal + commission - promoDiscount;
            return new CartViewModel
            {
                Lines = lines,
                ProductSubtotal = productSubtotal,
                WebsiteCommission = commission,
                PromoCode = cart.PromoCode,
                PromoPercent = cart.PromoPercent,
                PromoDiscount = promoDiscount,
                Total = total,
                PaymentMode = cart.PaymentMode
            };
        }
    }

    public class CartViewModel
    {
        public List<CartLineVM> Lines { get; set; } = new();
        public decimal ProductSubtotal { get; set; }
        public decimal WebsiteCommission { get; set; }
        public string? PromoCode { get; set; }
        public decimal PromoPercent { get; set; }
        public decimal PromoDiscount { get; set; }
        public decimal Total { get; set; }
        public string? PaymentMode { get; set; }
    }

    public class CartLineVM
    {
        public int BatchId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string SellerName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal Subtotal { get; set; }
    }
}
