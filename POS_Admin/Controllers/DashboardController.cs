
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS_Admin.Services;

namespace POS_Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly PosApiService _api;

        public DashboardController(PosApiService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            var token = User.FindFirst("access_token")?.Value;

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var dashboard =
                    await _api.GetDashboardDataAsync(token);

                return View(dashboard);
            }
            catch (HttpRequestException)
            {
                var dashboard = new Models.DashboardViewModel
                {
                    ErrorMessage =
                        "Unable to retrieve dashboard data. Make sure POS_API is running and your login session is valid."
                };

                return View(dashboard);
            }
        }
    }
}
