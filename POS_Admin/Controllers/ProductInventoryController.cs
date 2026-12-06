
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
        public async Task<IActionResult> Index(
    string tab = "products",
    string? productId = null)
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
                ViewBag.HighlightProductId = productId;

                return View(model);
            }
            catch (HttpRequestException)
            {
                ViewBag.ActiveTab = tab;
                ViewBag.HighlightProductId = productId;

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
                TempData[result.Success ? "Success" : "Error"] = result.Success
                    ? "Product details and quantity updated successfully."
                    : result.Message;
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to POS_API.";
            }

            return RedirectToAction(nameof(Index), new { tab = "products" });
        }

        // REMOVE PRODUCT (soft delete; preserves history)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveProduct(string id)
        {
            var token = GetToken();

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            try
            {
                var result = await _api.RemoveProductAsync(id, token);

                TempData[result.Success ? "Success" : "Error"] = result.Success ? "Product removed from the active product list. Existing inventory and sales history are retained." : result.Message;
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

            // Prevent adding already-expired inventory
            if (model.ExpirationDate.HasValue &&
                model.ExpirationDate.Value.Date < DateTime.Today)
            {
                TempData["Error"] = "Cannot add inventory. The expiration date has already passed.";
                return RedirectToAction(nameof(Index), new { tab = "inventory" });
            }

            try
            {
                model.MinimumStock = 5;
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

            var today = DateTime.UtcNow.Date;
            var rows = products.Select(product =>
            {
                var productInventory = inventory
                    .Where(item => string.Equals(item.ProductId, product.Id, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var totalQuantity = productInventory.Sum(item => item.Quantity);
                var availableInventory = productInventory
                    .Where(item => !item.ExpirationDate.HasValue || item.ExpirationDate.Value.Date >= today)
                    .ToList();
                var availableQuantity = availableInventory.Sum(item => item.Quantity);
                var currentExpirations = productInventory
                    .Where(item => item.Quantity > 0 && item.ExpirationDate.HasValue && item.ExpirationDate.Value.Date >= today)
                    .Select(item => item.ExpirationDate!.Value.Date)
                    .ToList();
                var expiredExpirations = productInventory
                    .Where(item => item.Quantity > 0 && item.ExpirationDate.HasValue && item.ExpirationDate.Value.Date < today)
                    .Select(item => item.ExpirationDate!.Value.Date)
                    .ToList();
                DateTime? displayExpiration = currentExpirations.Count > 0
                    ? currentExpirations.Min()
                    : expiredExpirations.Count > 0 ? expiredExpirations.Max() : null;
                var isExpired = totalQuantity > 0 && availableQuantity == 0;
                var isLowStock = availableQuantity < 5;
                var isExpiringSoon = currentExpirations.Any(date => date <= today.AddDays(30));
                var stockStatus = isExpired
                    ? "Expired"
                    : isLowStock ? "Low Stock"
                    : isExpiringSoon ? "Expiring Soon"
                    : "In Stock";

                return new ProductInventoryRowViewModel
                {
                    Product = product,
                    Quantity = totalQuantity,
                    AvailableQuantity = availableQuantity,
                    ExpirationDate = displayExpiration,
                    LastUpdated = productInventory.Count == 0 ? null : productInventory.Max(item => item.LastUpdated),
                    IsLowStock = isLowStock,
                    IsExpired = isExpired,
                    IsExpiringSoon = isExpiringSoon
                };
            }).ToList();
            return new ProductInventoryViewModel
            {
                Products = products,
                Inventory = inventory,
                ProductRows = rows,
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
