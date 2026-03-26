using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MinuteLeftMeals.Controllers
{
    [AllowAnonymous]
    public class BuyerPortalController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated ?? false)
            {
                if (User.IsInRole("Seller"))
                {
                    return RedirectToAction("Index", "SellerPortal");
                }

                if (User.IsInRole("Buyer"))
                {
                    return RedirectToAction("Sellers", "Buyer");
                }
            }

            return View();
        }
    }
}
