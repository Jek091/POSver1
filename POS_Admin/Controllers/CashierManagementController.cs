    
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS_Admin.Models;
using POS_Admin.Services;

namespace POS_Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CashierManagementController : Controller
    {
        private readonly PosApiService _api;

        public CashierManagementController(PosApiService api)
        {
            _api = api;
        }

        private string? GetToken()
        {
            return User.FindFirst("access_token")?.Value;
        }

        // DISPLAY CASHIER PAGE
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            var model = new CashierManagementViewModel
            {
                SuccessMessage = TempData["Success"]?.ToString(),
                ErrorMessage = TempData["Error"]?.ToString()
            };

            try
            {
                model.Cashiers = await _api.GetCashiersAsync(token);
            }
            catch (HttpRequestException)
            {
                model.ErrorMessage =
                    "Unable to retrieve cashier accounts. Please check POS_API.";
            }

            return View(model);
        }

        // CREATE CASHIER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CashierManagementViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please complete all fields correctly.";
                return RedirectToAction(nameof(Index));
            }

            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var result = await _api.CreateCashierAsync(
                    model.NewCashier,
                    token
                );

                TempData[result.Success ? "Success" : "Error"] =
                    result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index));
        }

        // EDIT CASHIER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            EditCashierFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid cashier information.";
                return RedirectToAction(nameof(Index));
            }

            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var result = await _api.EditCashierAsync(model, token);

                TempData[result.Success ? "Success" : "Error"] =
                    result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ACTIVATE / DEACTIVATE CASHIER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(
            string id,
            string status)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var result = await _api.ChangeCashierStatusAsync(
                    id,
                    status,
                    token
                );

                TempData[result.Success ? "Success" : "Error"] =
                    result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index));
        }

        // RESET CASHIER PASSWORD
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetCashierPasswordFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter matching passwords of at least 8 characters.";
                return RedirectToAction(nameof(Index));
            }

            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var result = await _api.ResetCashierPasswordAsync(
                    model,
                    token
                );

                TempData[result.Success ? "Success" : "Error"] =
                    result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
