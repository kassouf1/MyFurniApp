using Microsoft.AspNetCore.Mvc;

namespace FurniApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult SetTestCookie()
        {
            Response.Cookies.Append(
                "TestSession",
                "FakeSessionValue123",
                new CookieOptions
                {
                    HttpOnly = true,   
                    Secure = false,     
                    SameSite = SameSiteMode.Lax
                });

            return Content("Test cookie created.");
        }

    }
}
