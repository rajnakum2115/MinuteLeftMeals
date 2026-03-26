using System.Text.Json;

namespace MinuteLeftMeals.Models
{
    public class CartSession
    {
        public List<CartItemSession> Items { get; set; } = new();
        public string? PromoCode { get; set; }
        public decimal PromoPercent { get; set; } = 0m; // 0.10 = 10%
        public string? PaymentMode { get; set; } // e.g., "Pay at pickup", "Online"
    }

    public class CartItemSession
    {
        public int BatchId { get; set; }
        public int Quantity { get; set; }
    }

    public static class CartSessionExtensions
    {
        private static readonly JsonSerializerOptions _json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        public static void SetCart(this ISession session, CartSession cart)
        {
            var json = JsonSerializer.Serialize(cart, _json);
            session.SetString("CART", json);
        }
        public static CartSession GetCart(this ISession session)
        {
            var json = session.GetString("CART");
            if (string.IsNullOrEmpty(json)) return new CartSession();
            try { return JsonSerializer.Deserialize<CartSession>(json, _json) ?? new CartSession(); }
            catch { return new CartSession(); }
        }
        public static void ClearCart(this ISession session) => session.Remove("CART");
    }
}
