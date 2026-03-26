using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.ViewModels;

namespace MinuteLeftMeals.Controllers
{
    [Route("buyer/account")]
    public class BuyerAccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly MinuteLeftMeals.Data.ApplicationDbContext _db;

        private readonly IConfiguration _config;

        public BuyerAccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IConfiguration config,
            MinuteLeftMeals.Data.ApplicationDbContext db)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _config = config;
            _db = db;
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
            if (user == null || !await _userManager.IsInRoleAsync(user, "Buyer"))
            {
                ModelState.AddModelError(string.Empty, "Account not found or not a buyer account.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);
            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }
                return RedirectToAction("Index", "BuyerPortal");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpGet("register")]
        public IActionResult Register()
        {
            var model = new RegisterViewModel { Role = "Buyer" };
            return View(model);
        }

        [HttpPost("register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            model.Role = "Buyer";
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Enforce unique phone number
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
                Longitude = model.Longitude
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Buyer");
                // Persist Buyer profile with required 10-digit phone and address/location snapshot
                _db.Buyers.Add(new Buyer
                {
                    UserId = user.Id,
                    PhoneNumber = model.Phone,
                    DisplayName = model.DisplayName,
                    Email = model.Email,
                    Latitude = model.Latitude,
                    Longitude = model.Longitude
                });
                await _db.SaveChangesAsync();
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "BuyerPortal");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpPost("logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet("profile")]
        public async Task<IActionResult> Profile()
        {
            if (!(User?.Identity?.IsAuthenticated ?? false)) return RedirectToAction("Login");
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Login");
            var vm = new ProfileViewModel
            {
                DisplayName = user.DisplayName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Phone = user.PhoneNumber ?? string.Empty
            };
            return View(vm);
        }

        [HttpPost("profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Login");

            // Unique phone validation excluding current user
            var duplicate = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == model.Phone && u.Id != user.Id);
            if (duplicate != null)
            {
                ModelState.AddModelError("Phone", "This phone number is already associated with another account.");
                return View(model);
            }

            user.DisplayName = model.DisplayName;
            user.PhoneNumber = model.Phone;

            // Directly change email without verification (with uniqueness check)
            var currentEmail = user.Email ?? string.Empty;
            var newEmail = model.Email?.Trim() ?? string.Empty;
            if (!string.Equals(currentEmail, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                // Ensure new email isn't taken
                var existingByEmail = await _userManager.FindByEmailAsync(newEmail);
                if (existingByEmail != null && existingByEmail.Id != user.Id)
                {
                    ModelState.AddModelError("Email", "This email is already associated with another account.");
                    return View(model);
                }
                var setEmailRes = await _userManager.SetEmailAsync(user, newEmail);
                if (!setEmailRes.Succeeded)
                {
                    foreach (var e in setEmailRes.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    return View(model);
                }
                var setUserNameRes = await _userManager.SetUserNameAsync(user, newEmail);
                if (!setUserNameRes.Succeeded)
                {
                    foreach (var e in setUserNameRes.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    return View(model);
                }
                // Optionally mark confirmed in systems requiring confirmation
                user.EmailConfirmed = true;
            }

            await _userManager.UpdateAsync(user);

            // Update Buyer snapshot too
            var buyer = _db.Buyers.FirstOrDefault(b => b.UserId == user.Id);
            if (buyer != null)
            {
                buyer.DisplayName = model.DisplayName;
                buyer.PhoneNumber = model.Phone;
                buyer.Email = user.Email; // sync immediately
                await _db.SaveChangesAsync();
            }

            // Make the new identity data effective immediately in the current session
            await _signInManager.RefreshSignInAsync(user);

            TempData["ProfileSaved"] = true;
            return RedirectToAction("Profile");
        }

        // Removed confirm-email-change flow since verification is disabled per requirements
    }
}
