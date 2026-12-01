
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS_Admin.Models;
using POS_Admin.Services;

namespace POS_Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TransactionRecordsController : Controller
    {
        private readonly PosApiService _apiService;

        public TransactionRecordsController(
            PosApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> Index()
        {
            var model = new SalesHistoryViewModel();

            var token = User.FindFirst("access_token")?.Value;

            if (string.IsNullOrWhiteSpace(token))
            {
                model.ErrorMessage =
                    "Your login session could not be verified. Please log in again.";

                model.ActivityLogsErrorMessage =
                    "Activity logs cannot be loaded without an active login session.";

                return View(model);
            }

            // LOAD SALES HISTORY
            try
            {
                model.Transactions =
                    await _apiService.GetSalesHistoryAsync(token);

                model.TotalTransactions = model.Transactions.Count;

                model.TotalSales =
                    model.Transactions.Sum(x => x.TotalAmount);

                var today = DateTime.Today;

                model.TodaysSales = model.Transactions
                    .Where(x =>
                        x.TransactionDate.ToLocalTime().Date == today)
                    .Sum(x => x.TotalAmount);
            }
            catch (Exception)
            {
                model.ErrorMessage =
                    "Unable to retrieve sales history. Please check that the API is running.";
            }

            // LOAD ACTIVITY LOGS
            try
            {
                model.ActivityLogs =
                    await _apiService.GetActivityLogsAsync(token);
            }
            catch (Exception)
            {
                model.ActivityLogsErrorMessage =
                    "Unable to retrieve activity logs. Please check that the API is running and try again.";
            }

            return View(model);
        }
    }
}
