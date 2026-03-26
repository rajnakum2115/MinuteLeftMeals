using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MinuteLeftMeals.Controllers
{
    [AllowAnonymous]
    public class SellerPortalController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated ?? false)
            {
                if (User.IsInRole("Seller"))
                {
                    return RedirectToAction("Items", "Seller");
                }

                if (User.IsInRole("Buyer"))
                {
                    return RedirectToAction("Index", "BuyerPortal");
                }
            }

            return View();
        }
    }
}
