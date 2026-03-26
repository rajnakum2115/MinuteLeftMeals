using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace MinuteLeftMeals.Controllers
{
    [Route("seller/account")]
    public class SellerAccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _dbContext;
        private readonly IConfiguration _config;

        public SellerAccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext dbContext,
            IConfiguration config)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _dbContext = dbContext;
            _config = config;
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            var model = new LoginViewModel { ReturnUrl = returnUrl };
            return View(model);
        }

        [HttpPost("login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !await _userManager.IsInRoleAsync(user, "Seller"))
            {
                ModelState.AddModelError(string.Empty, "Account not found or not a seller account.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);
            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }
                return RedirectToAction("Index", "SellerPortal");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpGet("register")]
        public IActionResult Register()
        {
            var model = new RegisterViewModel { Role = "Seller" };
            return View(model);
        }

        [HttpPost("register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            model.Role = "Seller";
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Enforce unique phone number across all users
            var existingPhone = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == model.Phone);
            if (existingPhone != null)
            {
                ModelState.AddModelError("Phone", "This phone number is already associated with another account.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                DisplayName = model.DisplayName,
                PhoneNumber = model.Phone,
                Latitude = model.Latitude,
                Longitude = model.Longitude,
                AddressLine1 = model.AddressLine1,
                AddressLine2 = model.AddressLine2,
                City = model.City,
                State = model.State,
                PostalCode = model.PostalCode,
                Country = model.Country,
                IsSeller = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Seller");

            var seller = new Seller
            {
                UserId = user.Id,
                BusinessName = string.IsNullOrWhiteSpace(user.DisplayName)
                    ? (user.Email ?? user.UserName ?? "Seller")
                    : user.DisplayName,
                Description = null,
                PhoneNumber = user.PhoneNumber,
                Latitude = user.Latitude ?? 0,
                Longitude = user.Longitude ?? 0
            };

            try
            {
                _dbContext.Sellers.Add(seller);
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError(string.Empty, $"Failed to create seller profile: {ex.Message}");
                await _userManager.DeleteAsync(user);
                return View(model);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "SellerPortal");
        }

        [HttpPost("logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        // Seller profile
        [Authorize(Roles = "Seller")]
        [HttpGet("profile")]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var model = new ProfileViewModel
            {
                DisplayName = user.DisplayName ?? (user.Email ?? user.UserName ?? string.Empty),
                Email = user.Email ?? string.Empty,
                Phone = user.PhoneNumber ?? string.Empty
            };
            return View(model);
        }

        [Authorize(Roles = "Seller")]
        [HttpPost("profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // unique phone among all users except current
            var phoneOwner = await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == model.Phone && u.Id != user.Id);
            if (phoneOwner != null)
            {
                ModelState.AddModelError("Phone", "This phone number is already associated with another account.");
                return View(model);
            }

            // Update basic fields
            user.DisplayName = model.DisplayName;
            user.Email = model.Email;
            user.UserName = model.Email; // keep username in sync with email like registration
            user.PhoneNumber = model.Phone;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var err in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            // Sync seller profile
            var seller = await _dbContext.Sellers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (seller != null)
            {
                seller.BusinessName = model.DisplayName;
                seller.PhoneNumber = model.Phone;
                await _dbContext.SaveChangesAsync();
            }

            TempData["ProfileSaved"] = true;
            return RedirectToAction("Profile");
        }
    }
}
