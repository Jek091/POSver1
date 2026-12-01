
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS_Admin.Models;
using POS_Admin.Services;

namespace POS_Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductInventoryController : Controller
    {
        private readonly PosApiService _api;

        public ProductInventoryController(PosApiService api)
        {
            _api = api;
        }

        private string? GetToken()
        {
            return User.FindFirst("access_token")?.Value;
        }

        // MAIN PAGE
        [HttpGet]
        public async Task<IActionResult> Index(string tab = "products")
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var model = await LoadPageAsync(token);

                model.SuccessMessage = TempData["Success"]?.ToString();
                model.ErrorMessage = TempData["Error"]?.ToString();

                ViewBag.ActiveTab = tab;
                return View(model);
            }
            catch (HttpRequestException)
            {
                ViewBag.ActiveTab = tab;

                return View(new ProductInventoryViewModel
                {
                    ErrorMessage = "Unable to load product and inventory information. Please check POS_API."
                });
            }
        }

        // ADD PRODUCT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(ProductFormViewModel model)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid product information.";
                return RedirectToAction(nameof(Index), new { tab = "products" });
            }

            try
            {
                var result = await _api.AddProductAsync(model, token);

                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "products" });
        }

        // EDIT PRODUCT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(EditProductViewModel model)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid product information.";
                return RedirectToAction(nameof(Index), new { tab = "products" });
            }

            try
            {
                var result = await _api.UpdateProductAsync(model, token);

                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "products" });
        }

        // DEACTIVATE PRODUCT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateProduct(string id)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var result = await _api.DeactivateProductAsync(id, token);

                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "products" });
        }

        // ADD INVENTORY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddInventory(AddInventoryFormViewModel model)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid inventory information.";
                return RedirectToAction(nameof(Index), new { tab = "inventory" });
            }

            try
            {
                var result = await _api.AddInventoryAsync(model, token);

                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "inventory" });
        }

        // UPDATE INVENTORY BATCH
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInventory(
            InventoryUpdateFormViewModel model)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid inventory information.";
                return RedirectToAction(nameof(Index), new { tab = "inventory" });
            }

            try
            {
                var result = await _api.UpdateInventoryAsync(model, token);

                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "inventory" });
        }

        // RESTOCK INVENTORY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestockInventory(
            RestockInventoryFormViewModel model)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Restock quantity must be at least 1.";
                return RedirectToAction(nameof(Index), new { tab = "inventory" });
            }

            try
            {
                var result = await _api.RestockInventoryAsync(model, token);

                TempData[result.Success ? "Success" : "Error"] = result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "inventory" });
        }

        // LOAD ALL PRODUCT AND INVENTORY DATA

        private async Task<ProductInventoryViewModel> LoadPageAsync(string token)
        {
            var productsTask = _api.GetProductsAsync(token);
            var inventoryTask = _api.GetInventoryAsync(token);
            var lowStockTask = _api.GetLowStockInventoryAsync(token);
            var expiredTask = _api.GetExpiredInventoryAsync(token);

            await Task.WhenAll(
                productsTask,
                inventoryTask,
                lowStockTask,
                expiredTask
            );

            var products = productsTask.Result;
            var inventory = inventoryTask.Result;
            var lowStock = lowStockTask.Result;
            var expired = expiredTask.Result;

            // Get IDs of currently active products
            var activeProductIds = products
                .Select(p => p.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Keep inventory batches belonging to active products only
            inventory = inventory
                .Where(i => activeProductIds.Contains(i.ProductId))
                .ToList();

            lowStock = lowStock
                .Where(i => activeProductIds.Contains(i.ProductId))
                .ToList();

            expired = expired
                .Where(i => activeProductIds.Contains(i.ProductId))
                .ToList();

            // Match inventory batches with product names
            var productNames = products
                .Where(p => !string.IsNullOrWhiteSpace(p.Id))
                .ToDictionary(
                    p => p.Id,
                    p => p.ProductName,
                    StringComparer.OrdinalIgnoreCase
                );

            SetProductNames(inventory, productNames);
            SetProductNames(lowStock, productNames);
            SetProductNames(expired, productNames);

            return new ProductInventoryViewModel
            {
                Products = products,
                Inventory = inventory,
                LowStockInventory = lowStock,
                ExpiredInventory = expired
            };
        }


        private static void SetProductNames(
            List<InventoryBatchViewModel> inventory,
            Dictionary<string, string> productNames)
        {
            foreach (var item in inventory)
            {
                item.ProductName = productNames.TryGetValue(
                    item.ProductId,
                    out var name
                ) ? name : "Unknown Product";
            }
        }
    }
}
