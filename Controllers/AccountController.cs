using FurniApp.Data;
using FurniApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FurniApp.Services;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace FurniApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEncryptionService _encryption;

        public AccountController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IEncryptionService encryption)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _encryption = encryption;
        }

        [Authorize]
        public IActionResult Index()
        {
            return View();
        }

  
        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Email and password are required.";
                return View();
            }

            var identityUser = await _userManager.FindByEmailAsync(email);
            if (identityUser == null)
            {
                TempData["Error"] = "Invalid credentials. Try again.";
                return View();
            }

            var passwordCheck = await _signInManager.CheckPasswordSignInAsync(identityUser, password, false);
            if (!passwordCheck.Succeeded)
            {
                TempData["Error"] = "Invalid credentials. Try again.";
                return View();
            }

            // Find UserAccount row
            var userAccount = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.IdentityUserId == identityUser.Id);

            if (userAccount == null)
            {
                userAccount = new UserAccount
                {
                    Username = _encryption.Encrypt(identityUser.UserName ?? email),
                    Email = _encryption.Encrypt(identityUser.Email ?? email),
                    Password = identityUser.PasswordHash ?? "",
                    IdentityUserId = identityUser.Id
                };

                _context.UserAccounts.Add(userAccount);
                await _context.SaveChangesAsync();
            }

            // decrypt for internal use
            userAccount.Username = _encryption.SafeDecrypt(userAccount.Username);
            userAccount.Email = _encryption.SafeDecrypt(userAccount.Email);

            // -------------------------------
            // ✅ MERGE GUEST CART INTO USER CART
            // -------------------------------
            var sessionCart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart")
                              ?? new List<CartItem>();

            if (sessionCart.Any())
            {
                var userId = userAccount.Id;

                // Get user cart from DB
                var userCart = _context.CartItems.Where(c => c.UserAccountId == userId).ToList();

                foreach (var item in sessionCart)
                {
                    var existingItem = userCart.FirstOrDefault(c => c.ProductId == item.ProductId);

                    if (existingItem != null)
                    {
                        existingItem.Quantity += item.Quantity; // merge quantity
                    }
                    else
                    {
                        _context.CartItems.Add(new CartItem
                        {
                            UserAccountId = userId,
                            ProductId = item.ProductId,
                            Title = item.Title,
                            Price = item.Price,
                            Quantity = item.Quantity
                        });
                    }
                }

                await _context.SaveChangesAsync();

                // Clear session cart
                HttpContext.Session.Remove("Cart");
            }

            // --------------------------------
            // COMPLETE LOGIN
            // --------------------------------
            await _signInManager.SignOutAsync();
            await _signInManager.SignInWithClaimsAsync(
                identityUser,
                new AuthenticationProperties { IsPersistent = true },
                new[] { new Claim("UserId", userAccount.Id.ToString()) });

            TempData["Success"] = "Login successful!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }


        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

  
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string username, string email, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                TempData["Error"] = "All fields are required!";
                return View();
            }

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                TempData["Error"] = "Email already registered!";
                return View();
            }

            var identityUser = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(identityUser, password);
            if (!createResult.Succeeded)
            {
                TempData["Error"] = string.Join(" ", createResult.Errors.Select(e => e.Description));
                return View();
            }

            if (!await _roleManager.RoleExistsAsync("User"))
            {
                await _roleManager.CreateAsync(new IdentityRole("User"));
            }

            await _userManager.AddToRoleAsync(identityUser, "User");

            _context.UserAccounts.Add(new UserAccount
            {
                Username = _encryption.Encrypt(username),
                Email = _encryption.Encrypt(email),
                Password = identityUser.PasswordHash ?? "",
                IdentityUserId = identityUser.Id
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Account created successfully! You can now log in.";
            return RedirectToAction("Login");
        }
    }
}
