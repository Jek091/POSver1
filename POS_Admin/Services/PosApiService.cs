
using System.Net.Http.Headers;
using System.Net.Http.Json;
using POS_Admin.Models;

namespace POS_Admin.Services
{
    public class PosApiService
    {
        private readonly HttpClient _httpClient;

        public PosApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // =====================================================
        // LOGIN
        // =====================================================

        public async Task<LoginApiResponse?> LoginAsync(
            string username,
            string password)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "api/Login",
                new { username, password }
            );

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content
                .ReadFromJsonAsync<LoginApiResponse>();
        }

        // =====================================================
        // GENERIC GET REQUEST
        // =====================================================

        private async Task<T?> GetApiDataAsync<T>(
            string endpoint,
            string token)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                endpoint
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<T>();
        }

        // =====================================================
        // GENERIC POST / PUT / PATCH REQUEST
        // =====================================================

        private async Task<(bool Success, string Message)> SendApiRequestAsync(
            HttpMethod method,
            string endpoint,
            object payload,
            string token)
        {
            using var request = new HttpRequestMessage(method, endpoint);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            request.Content = JsonContent.Create(payload);

            using var response = await _httpClient.SendAsync(request);

            return (
                response.IsSuccessStatusCode,
                await ReadApiMessageAsync(response)
            );
        }

        // =====================================================
        // ACTIVITY LOGS
        // =====================================================

        public async Task<List<ActivityLogViewModel>> GetActivityLogsAsync(
            string token)
        {
            var result = await GetApiDataAsync<List<ActivityLogViewModel>>(
                "api/TransactionLogs",
                token
            );

            return result ?? new List<ActivityLogViewModel>();
        }

        // =====================================================
        // PRODUCT MANAGEMENT
        // =====================================================

        // GET ALL PRODUCTS

        public async Task<List<ProductItemViewModel>> GetProductsAsync(
            string token)
        {
            var result = await GetApiDataAsync<ProductListApiResponse>(
                "api/Products",
                token
            );

            return result?.Products ?? new List<ProductItemViewModel>();
        }

        // GET ONE PRODUCT

        public async Task<ProductItemViewModel?> GetProductByIdAsync(
            string id,
            string token)
        {
            return await GetApiDataAsync<ProductItemViewModel>(
                $"api/Products/{id}",
                token
            );
        }

        // ADD PRODUCT

        public async Task<(bool Success, string Message)> AddProductAsync(
            ProductFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Post,
                "api/Products",
                new
                {
                    productName = model.ProductName,
                    description = model.Description,
                    price = model.Price,
                    initialQuantity = model.InitialQuantity,
                    expirationDate = model.ExpirationDate
                },
                token
            );
        }

        // UPDATE PRODUCT

        public async Task<(bool Success, string Message)> UpdateProductAsync(
            EditProductViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Put,
                $"api/Products/{model.Id}",
                new
                {
                    productName = model.ProductName,
                    description = model.Description,
                    price = model.Price,
                    quantity = model.Quantity
                },
                token
            );
        }

        // REMOVE PRODUCT

        public async Task<(bool Success, string Message)> RemoveProductAsync(
            string id,
            string token)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Delete,
                $"api/Products/{id}"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);

            return (
                response.IsSuccessStatusCode,
                await ReadApiMessageAsync(response)
            );
        }

        // =====================================================
        // CASHIER MANAGEMENT
        // =====================================================

        // GET ALL CASHIERS

        public async Task<List<CashierAccountViewModel>> GetCashiersAsync(
            string token)
        {
            var result = await GetApiDataAsync<CashierManagementApiResponse>(
                "api/Cashiers",
                token
            );

            return result?.Cashiers ?? new List<CashierAccountViewModel>();
        }

        // CREATE CASHIER ACCOUNT

        public async Task<(bool Success, string Message)> CreateCashierAsync(
            CreateCashierFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Post,
                "api/Cashiers",
                new
                {
                    fullName = model.FullName,
                    username = model.Username,
                    password = model.Password
                },
                token
            );
        }

        // EDIT CASHIER INFORMATION

        public async Task<(bool Success, string Message)> EditCashierAsync(
            EditCashierFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Put,
                $"api/Cashiers/{model.UserId}",
                new
                {
                    fullName = model.FullName,
                    username = model.Username
                },
                token
            );
        }

        // ACTIVATE OR DEACTIVATE CASHIER

        public async Task<(bool Success, string Message)> ChangeCashierStatusAsync(
            string id,
            string status,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Patch,
                $"api/Cashiers/{id}/status",
                new
                {
                    status = status
                },
                token
            );
        }

        // RESET CASHIER PASSWORD

        public async Task<(bool Success, string Message)> ResetCashierPasswordAsync(
            ResetCashierPasswordFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Post,
                $"api/Cashiers/{model.UserId}/reset-password",
                new
                {
                    newPassword = model.NewPassword
                },
                token
            );
        }

        // =====================================================
        // INVENTORY MANAGEMENT
        // =====================================================

        // GET ALL INVENTORY

        public async Task<List<InventoryBatchViewModel>> GetInventoryAsync(
            string token)
        {
            var result = await GetApiDataAsync<InventoryListApiResponse>(
                "api/Inventory",
                token
            );

            return result?.Inventory ?? new List<InventoryBatchViewModel>();
        }

        // GET LOW STOCK INVENTORY

        public async Task<List<InventoryBatchViewModel>> GetLowStockInventoryAsync(
            string token)
        {
            var result = await GetApiDataAsync<InventoryListApiResponse>(
                "api/Inventory/low-stock",
                token
            );

            return result?.Inventory ?? new List<InventoryBatchViewModel>();
        }

        // GET EXPIRED INVENTORY

        public async Task<List<InventoryBatchViewModel>> GetExpiredInventoryAsync(
            string token)
        {
            var result = await GetApiDataAsync<InventoryListApiResponse>(
                "api/Inventory/expired",
                token
            );

            return result?.Inventory ?? new List<InventoryBatchViewModel>();
        }

        // ADD INVENTORY BATCH

        public async Task<(bool Success, string Message)> AddInventoryAsync(
            AddInventoryFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Post,
                "api/Inventory",
                new
                {
                    productId = model.ProductId,
                    quantity = model.Quantity,
                    minimumStock = model.MinimumStock,
                    expirationDate = model.ExpirationDate
                },
                token
            );
        }

        public async Task<(bool Success, string Message)> UpdateProductQuantityAsync(
            string productId,
            int quantity,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Put,
                $"api/Inventory/product/{productId}/quantity",
                new
                {
                    quantity
                },
                token
            );
        }
        // UPDATE INVENTORY BATCH

        public async Task<(bool Success, string Message)> UpdateInventoryAsync(
            InventoryUpdateFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Put,
                $"api/Inventory/{model.Id}",
                new
                {
                    quantity = model.Quantity,
                    minimumStock = model.MinimumStock,
                    expirationDate = model.ExpirationDate
                },
                token
            );
        }

        // RESTOCK INVENTORY BATCH

        public async Task<(bool Success, string Message)> RestockInventoryAsync(
            RestockInventoryFormViewModel model,
            string token)
        {
            return await SendApiRequestAsync(
                HttpMethod.Patch,
                $"api/Inventory/{model.Id}/restock",
                new
                {
                    quantity = model.Quantity
                },
                token
            );
        }

        // =====================================================
        // SALES HISTORY
        // =====================================================

        public async Task<List<SalesTransactionViewModel>> GetSalesHistoryAsync(
            string token)
        {
            var result = await GetApiDataAsync<SalesHistoryApiResponse>(
                "api/Transactions",
                token
            );

            return result?.Transactions
                ?? new List<SalesTransactionViewModel>();
        }

        // =====================================================
        // DASHBOARD DATA
        // =====================================================

        public async Task<DashboardViewModel> GetDashboardDataAsync(
            string token)
        {
            var transactionsTask =
                GetApiDataAsync<TransactionsApiResponse>(
                    "api/Transactions",
                    token
                );

            var productsTask =
                GetApiDataAsync<ProductsApiResponse>(
                    "api/Products",
                    token
                );

            var cashiersTask =
                GetApiDataAsync<CashiersApiResponse>(
                    "api/Cashiers",
                    token
                );

            var inventoryTask =
                GetApiDataAsync<InventoryApiResponse>(
                    "api/Inventory",
                    token
                );

            await Task.WhenAll(
                transactionsTask,
                productsTask,
                cashiersTask,
                inventoryTask
            );

            var transactions =
                transactionsTask.Result?.Transactions ?? new();

            var products =
                productsTask.Result?.Products ?? new();

            var cashiers =
                cashiersTask.Result?.Cashiers ?? new();

            var inventory =
                inventoryTask.Result?.Inventory ?? new();

            var today = DateTime.Today;

            var todaysTransactions = transactions
                .Where(x => x.TransactionDate.ToLocalTime().Date == today)
                .ToList();

            var dashboard = new DashboardViewModel
            {
                TodaysSales = todaysTransactions.Sum(x => x.TotalAmount),

                TotalTransactions = transactions.Count,

                TotalProducts = products.Count(x =>
                    string.Equals(
                        x.Status,
                        "Active",
                        StringComparison.OrdinalIgnoreCase
                    )
                ),

                ActiveCashiers = cashiers.Count(x =>
                    string.Equals(
                        x.Status,
                        "Active",
                        StringComparison.OrdinalIgnoreCase
                    )
                ),

                RecentTransactions = transactions
                    .OrderByDescending(x => x.TransactionDate)
                    .Select(x => new DashboardTransaction
                    {
                        TransactionNumber = x.TransactionNumber,
                        CashierUsername = x.CashierUsername,
                        TotalAmount = x.TotalAmount,
                        PaymentMethod = x.PaymentMethod,
                        TransactionDate = x.TransactionDate.ToLocalTime()
                    })
                    .ToList()
            };

            var productNames = products
                .Where(x => !string.IsNullOrWhiteSpace(x.Id))
                .ToDictionary(
                    x => x.Id,
                    x => x.ProductName,
                    StringComparer.OrdinalIgnoreCase
                );

            var todayUtc = DateTime.UtcNow.Date;
            var lowStockTotals = inventory
                .Where(item => item.Quantity > 0 &&
                    (!item.ExpirationDate.HasValue || item.ExpirationDate.Value.Date >= todayUtc))
                .GroupBy(item => item.ProductId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity), StringComparer.OrdinalIgnoreCase);

            foreach (var product in products)
            {
                if (string.IsNullOrWhiteSpace(product.Id) ||
                    !productNames.TryGetValue(product.Id, out var productName))
                {
                    continue;
                }

                var productQuantity = lowStockTotals.TryGetValue(product.Id, out var total)
                    ? total
                    : 0;

                if (productQuantity < 5)
                {
                    dashboard.InventoryAlerts.Add(new DashboardInventoryAlert
                    {
                        ProductId = product.Id,
                        ProductName = productName,
                        AlertType = "Low Stock",
                        Message = $"Low stock (fewer than 5 units; {productQuantity} available)."
                    });
                }
            }

            var expiredByProduct = inventory
                .Where(item => item.Quantity > 0 && item.ExpirationDate.HasValue &&
                    item.ExpirationDate.Value.Date < todayUtc)
                .GroupBy(item => item.ProductId, StringComparer.OrdinalIgnoreCase)
                .Select(group => new
                {
                    ProductId = group.Key,
                    EarliestExpiredDate = group.Min(item => item.ExpirationDate!.Value.Date)
                });

            foreach (var expiredProduct in expiredByProduct)
            {
                if (productNames.TryGetValue(expiredProduct.ProductId, out var productName))
                {
                    dashboard.InventoryAlerts.Add(new DashboardInventoryAlert
                    {
                        ProductId = expiredProduct.ProductId,
                        ProductName = productName,
                        AlertType = "Expired",
                        Message = $"Expired stock includes items from {expiredProduct.EarliestExpiredDate:MMM dd, yyyy}."
                    });
                }
            }

            return dashboard;
        }

        // =====================================================
        // READ API SUCCESS OR ERROR MESSAGE
        // =====================================================

        private async Task<string> ReadApiMessageAsync(
            HttpResponseMessage response)
        {
            try
            {
                var result = await response.Content
                    .ReadFromJsonAsync<ProductApiMessage>();

                if (!string.IsNullOrWhiteSpace(result?.Message))
                    return result.Message;
            }
            catch
            {
                // Use fallback message.
            }

            return response.IsSuccessStatusCode
                ? "Operation completed successfully."
                : $"Request failed: {(int)response.StatusCode} {response.ReasonPhrase}";
        }
    }

    // =====================================================
    // LOGIN API RESPONSE
    // =====================================================

    public class LoginApiResponse
    {
        public string? Message { get; set; }

        public string? Token { get; set; }

        public string? UserId { get; set; }

        public string? FullName { get; set; }

        public string? Username { get; set; }

        public string? Role { get; set; }

        public bool MustChangePassword { get; set; }
    }
}
