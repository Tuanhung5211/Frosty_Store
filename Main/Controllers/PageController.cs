using Microsoft.AspNetCore.Mvc;

namespace Main.Controllers
{
    public class PageController : Controller
    {
        [HttpGet]
        public IActionResult About()
        {
            return View();
        }

        [HttpGet]
        public IActionResult News()
        {
            return View();
        }

        // Alias cũ /Page/Support -> trung tâm hỗ trợ chuẩn.
        [HttpGet]
        public IActionResult Support()
        {
            return RedirectToAction("Index", "Support");
        }

        // Đường dẫn cũ /Page/Privacy chuyển sang trang chính sách của Frosty Store.
        [HttpGet]
        public IActionResult Privacy()
        {
            return RedirectToAction("Privacy", "Home");
        }
    }
}
