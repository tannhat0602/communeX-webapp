using System.Diagnostics;
using CommuneX.Models;
using Microsoft.AspNetCore.Mvc;

namespace CommuneX.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            // Nếu đã đăng nhập thì đưa thẳng vào màn chat
            if (User?.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Friends");
            }

            // Chưa đăng nhập -> hiện landing page giới thiệu
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
