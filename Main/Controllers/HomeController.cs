using Main.Data;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Main.Controllers
{
    public partial class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILibraryService _libraryService;
        private readonly IOrderFulfillmentService _fulfillmentService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            ApplicationDbContext context,
            ILibraryService libraryService,
            IOrderFulfillmentService fulfillmentService,
            ILogger<HomeController> logger)
        {
            _context = context;
            _libraryService = libraryService;
            _fulfillmentService = fulfillmentService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult NotFoundPage(int? statusCode = 404)
        {
            ViewData["StatusCode"] = statusCode ?? 404;

            return View("NotFound");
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
