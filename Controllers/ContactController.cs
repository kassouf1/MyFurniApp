using FurniApp.Data;
using FurniApp.Models;
using FurniApp.Services;
using Microsoft.AspNetCore.Mvc;
using System;

namespace FurniApp.Controllers
{
    public class ContactController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEncryptionService _encryption;

        public ContactController(ApplicationDbContext context, IEncryptionService encryption)
        {
            _context = context;
            _encryption = encryption;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new ContactMessage());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(ContactMessage model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fill in all required fields.";
                return View(model);
            }

            model.DateSent = DateTime.Now;

            model.Email = _encryption.Encrypt(model.Email);
            model.Message = _encryption.Encrypt(model.Message);

            _context.ContactMessages.Add(model);
            _context.SaveChanges();

            TempData["Success"] = "✅ Thank you for contacting us! We’ll get back to you soon.";
            return RedirectToAction("Index");
        }
        public IActionResult ViewMessage(int id)
        {
            var message = _context.ContactMessages.FirstOrDefault(m => m.Id == id);
            if (message == null)
                return NotFound();

            try
            {
                message.Email = _encryption.Decrypt(message.Email);
                message.Message = _encryption.Decrypt(message.Message);
            }
            catch
            {
                TempData["Error"] = "❌ Failed to decrypt message.";
            }

            return View(message);
        }
    }
}
