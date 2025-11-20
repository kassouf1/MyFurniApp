using FurniApp.Data;
using FurniApp.Models;
using FurniApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace FurniApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly string _imagePath;
        private readonly IEncryptionService _encryption;
        private readonly ILogger<AdminController> _logger;


        private readonly long _maxFileSize = 2 * 1024 * 1024; 
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private readonly string[] _allowedMimeTypes = { "image/jpeg", "image/png", "image/gif", "image/webp" };

        public AdminController(ApplicationDbContext context, IEncryptionService encryption,ILogger<AdminController> logger)
        {
            _context = context;
            _encryption = encryption;
            _logger = logger;
            _imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images");
        }

        private bool IsValidImage(IFormFile file, out string errorMessage)
        {
            errorMessage = "";

            if (file == null || file.Length == 0)
            {
                errorMessage = "Please upload a valid image file.";
                _logger.LogWarning("SECURITY WARNING: User attempted to upload an empty file ", file.ContentType);

                return false;
            }


            if (file.Length > _maxFileSize)
            {
                errorMessage = "Image is too large. Max size = 2MB.";
                _logger.LogWarning("SECURITY WARNING: User attempted to upload file with more than 2 mb", file.ContentType);

                return false;
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!_allowedExtensions.Contains(ext))
            {
                errorMessage = "Only JPG, PNG, GIF, WEBP images are allowed.";
                _logger.LogWarning("SECURITY WARNING: User attempted to upload file with invalid extension type", file.ContentType);

                return false;
            }

            if (!_allowedMimeTypes.Contains(file.ContentType))
            {
                errorMessage = "Invalid MIME type.";
                _logger.LogWarning("SECURITY WARNING: User attempted to upload file with invalid MIME type", file.ContentType);

                return false;
            }

            if (!HasValidSignature(file))
            {
                errorMessage = "Invalid or dangerous file detected.";
                _logger.LogWarning("SECURITY ALERT: Dangerous file signature detected", file.FileName);
                return false;
            }

            return true;
        }

       
        private bool HasValidSignature(IFormFile file)
        {
            byte[] header = new byte[8];

            using (var stream = file.OpenReadStream())
            {
                stream.Read(header, 0, header.Length);
            }

            if (header[0] == 0x89 && header[1] == 0x50) return true;

            if (header[0] == 0xFF && header[1] == 0xD8) return true;

            if (header[0] == 0x47 && header[1] == 0x49) return true;

            if (header[0] == 0x52 && header[1] == 0x49) return true;

            return false; 
        }

     
        public async Task<IActionResult> Index()
        {
            ViewBag.TotalProducts = await _context.Products.CountAsync();
            ViewBag.TotalOrders = await _context.Orders.CountAsync();
            ViewBag.TotalUsers = await _context.UserAccounts.CountAsync();
            ViewBag.TotalSales = await _context.Orders.SumAsync(o => (decimal?)o.Total) ?? 0;
            ViewBag.TotalMessages = _context.ContactMessages.Count();
            return View();
        }


        public async Task<IActionResult> Products()
        {
            return View(await _context.Products.ToListAsync());
        }

        [HttpGet]
        public IActionResult AddProduct() => View();

        [HttpPost]
        public async Task<IActionResult> AddProduct(Product product, IFormFile ImageFile)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(product);

                if (ImageFile != null)
                {
                    if (!IsValidImage(ImageFile, out var errorMessage))
                    {
                        _logger.LogWarning("Image upload failed validation ", errorMessage);
                        ModelState.AddModelError("ImageFile", errorMessage);
                        return View(product);
                    }

                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                    var path = Path.Combine(_imagePath, fileName);

                    using (var fs = new FileStream(path, FileMode.Create))
                        await ImageFile.CopyToAsync(fs);

                    product.Image = fileName;

                    _logger.LogInformation("Product image uploaded successfully: ", fileName);
                }

                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Products));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ERROR in AddProduct() while adding a product");

                TempData["Error"] = "Something went wrong while adding the product.";

                return View(product);
            }
        }
        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            return View(product);
        }


        [HttpPost]
        public async Task<IActionResult> EditProduct(Product product, IFormFile ImageFile)
        {
            var existing = await _context.Products.FindAsync(product.Id);
            if (existing == null) return NotFound();

            existing.Title = product.Title;
            existing.Price = product.Price;

            if (ImageFile != null)
            {
                if (!IsValidImage(ImageFile, out var error))
                {
                    ModelState.AddModelError("ImageFile", error);
                    return View(existing);
                }

                if (!string.IsNullOrEmpty(existing.Image))
                {
                    var oldPath = Path.Combine(_imagePath, existing.Image);
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                var fileName = Guid.NewGuid() + Path.GetExtension(ImageFile.FileName);
                var path = Path.Combine(_imagePath, fileName);

                using (var fs = new FileStream(path, FileMode.Create))
                    await ImageFile.CopyToAsync(fs);

                existing.Image = fileName;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product != null)
            {
                if (!string.IsNullOrEmpty(product.Image))
                {
                    var img = Path.Combine(_imagePath, product.Image);
                    if (System.IO.File.Exists(img))
                        System.IO.File.Delete(img);
                }

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Products));
        }

    
        public async Task<IActionResult> Users()
        {
            var users = await _context.UserAccounts.ToListAsync();
            foreach (var u in users)
            {
                u.Username = _encryption.SafeDecrypt(u.Username);
                u.Email = _encryption.SafeDecrypt(u.Email);
            }
            return View(users);
        }

        public async Task<IActionResult> SearchUser(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Content("Invalid email");

            var user = await _context.UserAccounts
                .FromSqlInterpolated($"SELECT * FROM UserAccounts WHERE Email = {email}")
                .FirstOrDefaultAsync();

            if (user == null)
                return Content("No user found.");

            user.Email = _encryption.SafeDecrypt(user.Email);
            user.Username = _encryption.SafeDecrypt(user.Username);

            return Content($"Found: {user.Username} ({user.Email})");
        }
        public async Task<IActionResult> Orders()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            foreach (var o in orders)
            {
                o.FirstName = _encryption.SafeDecrypt(o.FirstName);
                o.LastName = _encryption.SafeDecrypt(o.LastName);
                o.FullName = _encryption.SafeDecrypt(o.FullName);
                o.Address = _encryption.SafeDecrypt(o.Address);
                o.Email = _encryption.SafeDecrypt(o.Email);
                o.Phone = _encryption.SafeDecrypt(o.Phone);

                if (!string.IsNullOrEmpty(o.CompanyName))
                    o.CompanyName = _encryption.SafeDecrypt(o.CompanyName);

                if (!string.IsNullOrEmpty(o.State))
                    o.State = _encryption.SafeDecrypt(o.State);

                if (!string.IsNullOrEmpty(o.Country))
                    o.Country = _encryption.SafeDecrypt(o.Country);

                if (!string.IsNullOrEmpty(o.PostalCode))
                    o.PostalCode = _encryption.SafeDecrypt(o.PostalCode);

                if (!string.IsNullOrEmpty(o.Notes))
                    o.Notes = _encryption.SafeDecrypt(o.Notes);

                if (o.User != null)
                {
                    o.User.Username = _encryption.SafeDecrypt(o.User.Username);
                    o.User.Email = _encryption.SafeDecrypt(o.User.Email);
                }
            }

            return View(orders);
        }


        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            order.FirstName = _encryption.SafeDecrypt(order.FirstName);
            order.LastName = _encryption.SafeDecrypt(order.LastName);
            order.FullName = _encryption.SafeDecrypt(order.FullName);
            order.Address = _encryption.SafeDecrypt(order.Address);
            order.Email = _encryption.SafeDecrypt(order.Email);
            order.Phone = _encryption.SafeDecrypt(order.Phone);

            if (!string.IsNullOrEmpty(order.CompanyName))
                order.CompanyName = _encryption.SafeDecrypt(order.CompanyName);

            if (!string.IsNullOrEmpty(order.State))
                order.State = _encryption.SafeDecrypt(order.State);

            if (!string.IsNullOrEmpty(order.Country))
                order.Country = _encryption.SafeDecrypt(order.Country);

            if (!string.IsNullOrEmpty(order.PostalCode))
                order.PostalCode = _encryption.SafeDecrypt(order.PostalCode);

            if (!string.IsNullOrEmpty(order.Notes))
                order.Notes = _encryption.SafeDecrypt(order.Notes);

            if (order.User != null)
            {
                order.User.Username = _encryption.SafeDecrypt(order.User.Username);
                order.User.Email = _encryption.SafeDecrypt(order.User.Email);
            }

            return View(order);
        }
        public IActionResult ContactMessages()
        {
            var messages = _context.ContactMessages
                .OrderByDescending(m => m.DateSent)
                .ToList();

            foreach (var msg in messages)
            {
                msg.Email = _encryption.SafeDecrypt(msg.Email);
                msg.Message = _encryption.SafeDecrypt(msg.Message);
            }

            return View("ContactMessages", messages); 
        }
        public IActionResult ViewMessage(int id)
        {
            var message = _context.ContactMessages.FirstOrDefault(m => m.Id == id);
            if (message == null)
                return NotFound();

            message.Email = _encryption.SafeDecrypt(message.Email);
            message.Message = _encryption.SafeDecrypt(message.Message);

            return View(message);
        }
        public IActionResult DeleteMessage(int id)
        {
            var message = _context.ContactMessages.FirstOrDefault(m => m.Id == id);

            if (message != null)
            {
                _context.ContactMessages.Remove(message);
                _context.SaveChanges();
            }

            return RedirectToAction("ContactMessages");
        }


    }
}
