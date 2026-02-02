using Microsoft.AspNetCore.Mvc;
using CurrencyTracker.Services;

namespace CurrencyTracker.Controllers
{
    public class CurrencyController : Controller
    {
        private readonly CurrencyService _currencyService;

        public CurrencyController(CurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetData(string period = "week")
        {
            try
            {
                var data = await _currencyService.GetRatesByPeriodAsync(period);
                return Json(data);
            }
            catch (Exception ex)
            {
                return Content($"Error: {ex.Message} \n Inner: {ex.InnerException?.Message}");
            }
        }
    }
}