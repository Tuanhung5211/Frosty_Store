using Main.Data.Dapper;
using Microsoft.AspNetCore.Mvc;

namespace Main.Controllers
{
    /// <summary>Trang Top Charts công khai - ai cũng xem được, không cần đăng nhập.</summary>
    public class TopChartsController : Controller
    {
        private readonly TopChartRepository _topChartRepository;

        public TopChartsController(TopChartRepository topChartRepository)
        {
            _topChartRepository = topChartRepository;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var games = _topChartRepository.GetTopSellingGames(20);

            return View(games);
        }
    }
}
